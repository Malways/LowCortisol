using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 경로 추종(seek) + 분산(separation)을 힘으로 합쳐 Rigidbody2D 를 이동시킨다.
    /// 위치를 직접 옮기지 않으므로 넉백·미끄러짐 같은 물리 반응이 그대로 살아난다.
    /// 기절 중에는 조종력을 주지 않아 물리(관성+마찰)만으로 움직인다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PathFollower2D))]
    public class EnemySteering2D : MonoBehaviour
    {
        [Header("이동")]
        [Tooltip("목표로 하는 최고 속도.")]
        [SerializeField] private float moveSpeed = 3f;

        [Tooltip("원하는 속도로 얼마나 강하게 복귀할지. 낮을수록 더 미끄러지듯 움직인다.")]
        [SerializeField] private float steeringGain = 10f;

        [Tooltip("분산 힘의 가중치. 높을수록 서로 멀찍이 벌어진다.")]
        [SerializeField] private float separationWeight = 1.5f;

        [Header("막판 광폭화 (마지막 웨이포인트 통과 시)")]
        [Tooltip("광폭화 시 속도에 곱해지는 배율.")]
        [SerializeField] private float enrageSpeedMultiplier = 5f;

        [Tooltip("광폭화 시 회전 반경에 곱해지는 배율. (조향력을 그만큼 낮춰 더 넓게 돈다.)")]
        [SerializeField] private float enrageTurnRadiusMultiplier = 2f;

        [Tooltip("광폭화 시 스프라이트 색.")]
        [SerializeField] private Color enrageColor = Color.red;

        [Tooltip("분노해서 돌아갈 때 이 중 하나를 무작위로 재생.")]
        [SerializeField] private AudioClip[] enrageSounds;

        [Tooltip("유인 중 이 레이어에 닿으면 유인이 풀린다. (벽)")]
        [SerializeField] private LayerMask wallLayer;

        [Tooltip("유인이 풀린 뒤 다시 움직이기까지 멈춰 있는 시간(초).")]
        [SerializeField] private float lureReleasePause = 0.5f;

        [Tooltip("유인이 이 시간 이상 지속되면(벽에 못 닿음 등) 강제로 해제한다(초).")]
        [SerializeField] private float lureMaxDuration = 5f;

        [Tooltip("도움 요청(help)으로 벽에 닿은 뒤 붙잡혀 있는(스턴) 시간(초).")]
        [SerializeField] private float helpStunDuration = 5f;

        private Rigidbody2D _rb;
        private PathFollower2D _path;
        private Separation2D _separation;  // 선택 — 없으면 분산 없이 동작
        private SpriteRenderer _sr;        // 선택 — 없으면 색 변경 생략
        private EnemyAnimator2D _animator; // 선택 — 없으면 애니 속도 변경 생략
        private EnemyStats _stats;         // 선택 — 휴식 시 스트레스/색 복원용
        private SpeechBubble2D _bubble;    // 선택 — 유인 대사용

        private float _stunTimer;
        private bool _enraged;      // 광폭화/휴식/겁먹음 1회성 보장
        private bool _resting;      // 휴식(점심/퇴근) 상태 — 색은 안 변함
        private bool _endOfDay;     // 퇴근(저녁 업무 종료) — 휴식이되 대사가 다름
        private bool _scared;       // 겁먹음(화재경보) 상태 — 색은 안 변함
        private bool _lured;        // 유인 상태 — 타워로 이동
        private Vector2 _lureTarget;
        private float _lureTimer;   // 유인 지속 시간 (타임아웃용)
        private readonly HashSet<object> _luredBy = new HashSet<object>(); // 이미 홀린 타워들 (타워별 1회)
        private bool _help;         // 도움 요청 상태 — 타워로 이동
        private Vector2 _helpTarget;
        private object _helpSource;  // 현재 붙잡혀 있는 타워 (정원 계산용). 도움 종료 시 null.
        private readonly HashSet<object> _helpedBy = new HashSet<object>(); // 이미 도운 타워들 (타워별 1회)

        /// <summary>현재 도움으로 붙잡혀 있는 타워(source). 없으면 null.</summary>
        public object HelpSource => _helpSource;

        /// <summary>현재 기절 상태인지.</summary>
        public bool IsStunned => _stunTimer > 0f;

        /// <summary>광폭화/휴식 등으로 역행 중인지.</summary>
        public bool IsEnraged => _enraged;

        /// <summary>휴식(점심/퇴근) 상태인지.</summary>
        public bool IsResting => _resting;

        /// <summary>퇴근(저녁 업무 종료) 상태인지. (휴식의 세부 구분)</summary>
        public bool IsEndOfDayRest => _endOfDay;

        /// <summary>겁먹음(화재경보) 상태인지.</summary>
        public bool IsScared => _scared;

        /// <summary>해당 타워(source)에 유인 가능한지. (분노/유인/도움(읽는 중 포함) 중이 아니고, 그 타워에 아직 안 걸림)</summary>
        public bool CanBeLured(object source) =>
            source != null && !_enraged && !_lured && _helpSource == null && !_luredBy.Contains(source);

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _path = GetComponent<PathFollower2D>();
            _separation = GetComponent<Separation2D>();
            _sr = GetComponent<SpriteRenderer>();
            _animator = GetComponent<EnemyAnimator2D>();
            _stats = GetComponent<EnemyStats>();
            _bubble = GetComponentInChildren<SpeechBubble2D>();
        }

        private void FixedUpdate()
        {
            // 기절 중: 조종력 없이 물리만. 넉백 관성 + 마찰(linearDamping)로 미끄러지다 멈춘다.
            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.fixedDeltaTime;
                if (_stunTimer <= 0f && !_lured && !_help)
                {
                    _helpSource = null;                        // 붙잡힘 종료 → 타워 정원 반환
                    if (_animator != null) _animator.SetPaused(false); // 애니 재개
                    _path.SnapToNearestWaypoint();             // 스턴 종료 → 가장 가까운 웨이포인트부터 재개
                }
                return;
            }

            // 유인/도움 중이 아닐 때만 경로 끝/시작 처리.
            if (!_lured && !_help)
            {
                // 역행으로 시작 지점까지 되돌아왔다: 제거.
                if (_path.ReachedStart)
                {
                    Destroy(gameObject);
                    return;
                }

                // 마지막 웨이포인트 통과(목적지 도달=혼남): 방문 집계 후 광폭화하고 역행.
                if (_path.ReachedEnd)
                {
                    GameOverManager.Instance?.RegisterVisit(); // 하루 5회면 게임오버
                    Enrage();
                    return;
                }
            }

            // 유인이 너무 오래 지속되면(벽에 못 닿음 등) 강제 해제.
            if (_lured)
            {
                _lureTimer += Time.fixedDeltaTime;
                if (_lureTimer >= lureMaxDuration)
                {
                    ReleaseLure();
                    return;
                }
            }

            // 유인/도움 중이면 웨이포인트 대신 타워 방향으로.
            Vector2 seekDir =
                _lured ? (_lureTarget - (Vector2)transform.position).normalized
                : _help ? (_helpTarget - (Vector2)transform.position).normalized
                : _path.DirectionToTarget();
            Vector2 seek = seekDir * moveSpeed;
            Vector2 separate = _separation != null
                ? _separation.Compute() * (moveSpeed * separationWeight)
                : Vector2.zero;

            // separation에서 '뒤로 미는' 성분을 제거 → 전진 속도를 깎지 않고 옆으로만 벌린다.
            // (무리와 정면으로 만나도 경로를 거슬러 멈추지 않게 하는 핵심.)
            float backward = Vector2.Dot(separate, seekDir);
            if (backward < 0f)
                separate -= seekDir * backward;

            Vector2 desired = Vector2.ClampMagnitude(seek + separate, moveSpeed);

            // 원하는 속도와 현재 속도의 차이를 힘으로 — 넉백당하면 여기서 서서히 복귀.
            Vector2 steering = (desired - _rb.linearVelocity) * steeringGain;
            _rb.AddForce(steering, ForceMode2D.Force);
        }

        /// <summary>타워·폭발 등에서 호출. 즉각적인 밀림을 준다.</summary>
        public void ApplyKnockback(Vector2 impulse)
        {
            _rb.AddForce(impulse, ForceMode2D.Impulse);
        }

        /// <summary>지정 시간 동안 기절시킨다. 이동 조종은 멈추지만 물리 반응은 유지된다.</summary>
        public void Stun(float duration)
        {
            _stunTimer = Mathf.Max(_stunTimer, duration);
        }

        /// <summary>유인 — 웨이포인트 대신 target 방향으로 이동. source 타워엔 이후 다시 안 걸린다.</summary>
        public void ApplyLure(Vector2 target, object source)
        {
            if (!CanBeLured(source)) return;

            _lured = true;
            _lureTimer = 0f;
            _luredBy.Add(source);   // 이 타워엔 재유인 안 됨 (다른 타워엔 걸림)
            _lureTarget = target;

            if (_stats != null) _stats.SetLured(true);     // 홀린 틴트
            if (_bubble != null) _bubble.ShowLuredLine();  // 유인 대사 0.8초
        }

        /// <summary>유인 해제 — 다시 경로로. 벽에 닿았을 때 호출.</summary>
        public void ReleaseLure()
        {
            if (!_lured) return;
            _lured = false;

            if (_stats != null) _stats.SetLured(false);     // 틴트 해제
            if (_bubble != null) _bubble.ShowFooledLine();  // "속았다" 대사

            Stun(lureReleasePause); // 잠깐 멍하니 서 있다가 다시 이동
        }

        /// <summary>해당 타워(source)에 도움 대상이 될 수 있는지. (특수 상태·스턴 중이 아니고, 그 타워엔 아직 안 걸림)</summary>
        public bool CanBeHelped(object source) =>
            source != null && !_enraged && !_lured && !_help && _stunTimer <= 0f && !_helpedBy.Contains(source);

        public void ApplyHelp(Vector2 target, object source)
        {
            if (!CanBeHelped(source)) return;

            _help = true;
            _helpTarget = target;
            _helpSource = source;  // 이 타워의 정원 한 자리 차지
            _helpedBy.Add(source); // 이 타워엔 재적용 안 됨 (다른 타워엔 걸림)

            if (_bubble != null) _bubble.ShowHelpLine(); // 오는 길 대사
        }

        /// <summary>도움 해제 — 벽에 닿아 붙잡힘. 대사 시퀀스 + helpStunDuration 스턴 후 재개.</summary>
        public void ReleaseHelp()
        {
            if (!_help) return;
            _help = false;

            if (_bubble != null) _bubble.PlayHelpStunSequence(helpStunDuration); // 읽기→중얼→마무리
            if (_animator != null) _animator.SetPaused(true); // 도움 주는 동안 이동 애니 정지
            Stun(helpStunDuration); // 5초간 붙잡힘
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            bool isWall = (wallLayer.value & (1 << collision.gameObject.layer)) != 0;
            if (!isWall) return;

            if (_lured) ReleaseLure();      // 유인 중 벽 → 해제
            else if (_help) ReleaseHelp();  // 도움 중 벽 → 붙잡힘
        }

        /// <summary>
        /// 광폭화. 속도·회전 반경을 올리고 빨갛게 변한 뒤 경로를 역행시켜 시작 지점으로 향한다.
        /// 마지막 웨이포인트 통과 또는 스트레스 최대치에서 호출. 1회성.
        /// </summary>
        public void Enrage()
        {
            if (Rush(tintRed: true, playSound: true, ignoreColliders: true) && _stats != null)
            {
                _stats.GiveEnrageReward(); // 분노 시 직급별 보상

                // 사장이 분노하면 즉시 엔딩(승리) 연출 → EndingScene.
                if (_stats.Title == "사장" && GameOverManager.Instance != null)
                    GameOverManager.Instance.TriggerEnding();
            }
        }

        /// <summary>
        /// 휴식(점심). 분노와 이동 로직은 같지만 빨개지지 않고, 누적 스트레스를 없애고 색을 되돌린다.
        /// 콜라이더는 유지 → 서로 분산(Separation)하며 나간다. 1회성.
        /// </summary>
        public void Rest() => DoRest(endOfDay: false);

        /// <summary>저녁 업무 종료 퇴근. 휴식과 동일하지만 대사가 다르다.</summary>
        public void LeaveWork() => DoRest(endOfDay: true);

        private void DoRest(bool endOfDay)
        {
            if (Rush(tintRed: false, playSound: false, ignoreColliders: false))
            {
                _resting = true;
                _endOfDay = endOfDay;
                if (_stats != null) _stats.ResetStress(); // 스트레스 0 + 색 복원
            }
        }

        /// <summary>
        /// 겁먹음(화재경보). 휴식과 이동 로직은 같지만(빠르게 역행, 색 안 변함) 스트레스는 유지한다. 1회성.
        /// </summary>
        public void Scared()
        {
            if (Rush(tintRed: false, playSound: false, ignoreColliders: false))
            {
                _scared = true;
                if (_stats != null)
                {
                    _stats.SetScared(true);        // 어둡게
                    _stats.GiveEnrageReward();     // 대피 = 돈 지급 (직급별)
                }
            }
        }

        /// <summary>분노/휴식/겁먹음 공통 — 속도·회전·애니 가속, (옵션)콜라이더 무시, 역행. 실제 적용됐으면 true.</summary>
        private bool Rush(bool tintRed, bool playSound, bool ignoreColliders)
        {
            if (_enraged) return false;  // 누적 방지 — 한 번만
            _enraged = true;

            // 유인/도움으로 타워를 목표하고 있었다면 해제 → 아래 _path.Reverse() 로 경로 복귀.
            if (_lured)
            {
                _lured = false;
                if (_stats != null) _stats.SetLured(false); // 유인 틴트 해제
            }
            _help = false;
            _helpSource = null; // 타워 정원 반환

            // 도움 등으로 붙잡혀(스턴) 있었어도 즉시 풀고 돌진한다.
            if (_stunTimer > 0f)
            {
                _stunTimer = 0f;
                if (_animator != null) _animator.SetPaused(false); // 멈춰있던 애니 재개
            }

            moveSpeed *= enrageSpeedMultiplier;

            // 회전 반경 ↑ = 조향력 ↓ (조향이 약할수록 더 넓은 호를 그리며 돈다).
            steeringGain /= Mathf.Max(0.01f, enrageTurnRadiusMultiplier);

            if (tintRed && _sr != null)
                _sr.color = enrageColor;

            if (_animator != null)
                _animator.MultiplySpeed(enrageSpeedMultiplier);  // 애니 속도도 동일 배율

            // (분노만) 모든 콜라이더를 무시 — 무리·벽을 뚫고 시작 지점으로 직행한다.
            // 휴식은 콜라이더를 유지해 Separation 분산이 계속 작동한다.
            if (ignoreColliders)
                foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
                    col.enabled = false;

            if (playSound)
                PlayEnrageSound();

            _path.Reverse();  // 역행하여 시작 지점으로
            return true;
        }

        /// <summary>분노 사운드 배열에서 하나를 무작위로, 공유 SfxManager 로 재생.</summary>
        private void PlayEnrageSound()
        {
            if (enrageSounds == null || enrageSounds.Length == 0) return;

            AudioClip clip = enrageSounds[Random.Range(0, enrageSounds.Length)];
            if (clip == null) return;

            if (SfxManager.Instance != null)
                SfxManager.Instance.PlayOneShot(clip, 0.1f);                 // 공유 AudioSource 하나로
            else
                AudioSource.PlayClipAtPoint(clip, transform.position, 0.1f); // 매니저 없을 때 폴백
        }
    }
}
