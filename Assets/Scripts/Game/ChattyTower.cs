using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 잔소리 타워. 사거리 내 가장 앞선 유효 적을 빔으로 계속 붙잡고 지속 스트레스를 준다.
    /// 같은 적을 오래 잡을수록 스트레스가 baseDps→maxDps 로 점점 세진다(열받음).
    /// 빔을 따라 이모지/말풍선이 타워→적으로 날아가 "대화(잔소리)" 느낌을 준다.
    /// </summary>
    public class ChattyTower : MonoBehaviour, ITooltipTarget, ITowerRange, ISellableTower, IUpgradableTower, ILunchBuffable
    {
        [Header("정보 (툴팁 표시)")]
        [SerializeField] private string towerName = "Chatty 타워";
        [TextArea]
        [SerializeField] private string description = "가장 앞선 직원을 붙잡고 잔소리한다. 오래 붙잡을수록 매워진다.";

        [Header("업그레이드")]
        [Tooltip("업그레이드 단계 (기본 0).")]
        [SerializeField] private int upgradeLevel = 0;

        [Header("공격")]
        [Tooltip("사거리.")]
        [SerializeField] private float range = 4f;

        [Tooltip("적을 감지할 레이어.")]
        [SerializeField] private LayerMask enemyMask;

        [Tooltip("붙잡은 직후 초당 스트레스.")]
        [SerializeField] private float baseDps = 3f;

        [Tooltip("최대 초당 스트레스.")]
        [SerializeField] private float maxDps = 14f;

        [Tooltip("baseDps→maxDps 까지 걸리는 시간(초).")]
        [SerializeField] private float rampTime = 3f;

        [Tooltip("스트레스를 적용하는 틱 간격(초).")]
        [SerializeField] private float damageInterval = 0.1f;

        [Tooltip("틱마다 적을 타워 반대쪽으로 밀어내는 넉백 세기. 0이면 없음.")]
        [SerializeField] private float knockbackForce = 0.5f;

        [Tooltip("피해 틱마다 재생할 사운드.")]
        [SerializeField] private AudioClip damageSound;

        [Range(0f, 1f)]
        [SerializeField] private float damageVolume = 0.25f;

        [Tooltip("붙잡힌 적이 맞장구 대사를 뱉는 간격(초).")]
        [SerializeField] private float chattyLineInterval = 1.5f;

        [Header("빔 (LineRenderer)")]
        [Tooltip("타워↔적을 잇는 빔. 비우면 빔 생략(효과는 정상).")]
        [SerializeField] private LineRenderer beam;

        [Tooltip("갓 붙잡았을 때 빔 색.")]
        [SerializeField] private Color beamCoolColor = new Color(1f, 0.9f, 0.3f, 0.8f);

        [Tooltip("열받았을 때 빔 색.")]
        [SerializeField] private Color beamHotColor = new Color(1f, 0.2f, 0.2f, 0.9f);

        [Header("이모지 (선을 타고 이동)")]
        [Tooltip("이모지로 쓸 SpriteRenderer 프리팹.")]
        [SerializeField] private SpriteRenderer emojiPrefab;

        [Tooltip("무작위로 띄울 이모지 스프라이트들.")]
        [SerializeField] private Sprite[] emojiSprites;

        [Tooltip("이모지 하나가 타워→적까지 흐르는 시간(초).")]
        [SerializeField] private float emojiTravelTime = 0.6f;

        [Tooltip("선 위에 유지할 이모지 최소 개수 (가까울 때).")]
        [SerializeField] private int minEmojiCount = 3;

        [Tooltip("선 위에 유지할 이모지 최대 개수 (사거리 끝일 때).")]
        [SerializeField] private int maxEmojiCount = 10;

        [SerializeField] private float emojiScale = 1f;

        private readonly Collider2D[] _buffer = new Collider2D[32];
        private EnemySteering2D _target;
        private EnemyStats _targetStats;
        private SpeechBubble2D _targetBubble;
        private float _focusTime;
        private float _damageTimer;
        private float _chattyTimer;

        private readonly List<SpriteRenderer> _stream = new List<SpriteRenderer>(); // 흐르는 이모지들
        private readonly Queue<SpriteRenderer> _emojiPool = new Queue<SpriteRenderer>();
        private float _flow; // 0~1 전역 흐름 위상
        private float _beamBaseWidth = 0.1f;

        // ITowerRange — 호버 사거리 표시.
        public float Range => range;
        public Vector3 Center => transform.position;

        private void Awake()
        {
            if (beam != null)
            {
                beam.useWorldSpace = true;
                beam.positionCount = 2;
                beam.enabled = false;
                _beamBaseWidth = beam.widthMultiplier; // 기본 두께 기억 (열받으면 배로)
            }
        }

        private void Update()
        {
            if (GameClock.AttacksPaused) { ClearTarget(); return; }

            AcquireOrKeepTarget();

            if (_target != null)
            {
                // 열받음 램프.
                _focusTime = Mathf.Min(_focusTime + Time.deltaTime, rampTime);
                float ratio = rampTime > 0f ? _focusTime / rampTime : 1f;
                float dps = Mathf.Lerp(baseDps, maxDps, ratio);

                // 0.1초 틱마다 스트레스 적용.
                _damageTimer += Time.deltaTime;
                if (_damageTimer >= damageInterval)
                {
                    _damageTimer -= damageInterval;
                    if (_targetStats != null)
                        _targetStats.AddStressSilent(dps * damageInterval);

                    // 타워 반대쪽으로 살짝 밀어냄.
                    if (knockbackForce > 0f)
                    {
                        Vector2 away = (Vector2)_target.transform.position - (Vector2)transform.position;
                        if (away.sqrMagnitude > 0.0001f)
                            _target.ApplyKnockback(away.normalized * knockbackForce);
                    }

                    PlayDamageSound();
                }

                // 붙잡힌 적이 주기적으로 맞장구. (사장은 잔소리에 대답하지 않음)
                _chattyTimer += Time.deltaTime;
                if (_chattyTimer >= chattyLineInterval)
                {
                    _chattyTimer -= chattyLineInterval;
                    if (_targetBubble != null && (_targetStats == null || _targetStats.Title != "사장"))
                        _targetBubble.ShowChattyLine();
                }

                UpdateBeam(ratio);
                UpdateEmojiStream();
            }
            else
            {
                if (beam != null) beam.enabled = false;
                ClearEmojiStream();
            }
        }

        // --- 타깃 ---

        private void AcquireOrKeepTarget()
        {
            // 현재 타깃이 유효하면 계속 붙잡아 램프 유지.
            if (IsValid(_target)) return;

            EnemySteering2D newT = FindFrontmostValid();
            if (newT != _target)
            {
                _target = newT;
                _targetStats = newT != null ? newT.GetComponent<EnemyStats>() : null;
                _targetBubble = newT != null ? newT.GetComponentInChildren<SpeechBubble2D>() : null;
                _focusTime = 0f;    // 타깃 바뀌면 열받음 초기화
                _damageTimer = 0f;  // 틱 타이머도 초기화
                _chattyTimer = 0f;
            }
        }

        private bool IsValid(EnemySteering2D e)
        {
            if (e == null || e.IsEnraged) return false;
            return ((Vector2)e.transform.position - (Vector2)transform.position).sqrMagnitude <= range * range;
        }

        private EnemySteering2D FindFrontmostValid()
        {
            int count = Physics2D.OverlapCircleNonAlloc(transform.position, range, _buffer, enemyMask);
            EnemySteering2D best = null;
            float bestProgress = float.NegativeInfinity;

            for (int i = 0; i < count; i++)
            {
                if (_buffer[i] == null) continue;
                var steer = _buffer[i].GetComponentInParent<EnemySteering2D>();
                if (steer == null || steer.IsEnraged) continue;
                var path = _buffer[i].GetComponentInParent<PathFollower2D>();
                if (path == null) continue;

                if (path.PathProgress > bestProgress)
                {
                    bestProgress = path.PathProgress;
                    best = steer;
                }
            }
            return best;
        }

        private void ClearTarget()
        {
            _target = null;
            _targetStats = null;
            _focusTime = 0f;
            if (beam != null) beam.enabled = false;
            ClearEmojiStream();
        }

        // --- 빔 ---

        private void UpdateBeam(float ratio)
        {
            if (beam == null) return;
            beam.enabled = true;
            beam.SetPosition(0, transform.position);
            beam.SetPosition(1, _target.transform.position);

            Color c = Color.Lerp(beamCoolColor, beamHotColor, ratio); // 열받을수록 붉게
            beam.startColor = c;
            beam.endColor = c;

            beam.widthMultiplier = _beamBaseWidth * Mathf.Lerp(1f, 2f, ratio); // 공격력↑ → 최대 2배 굵게
        }

        // --- 이모지 스트림 (거리 비례 개수, 선 위 균등 흐름) ---

        private void UpdateEmojiStream()
        {
            if (emojiPrefab == null) return;

            Vector3 a = transform.position;
            Vector3 b = _target.transform.position;
            float dist = Vector2.Distance(a, b);

            // 거리 비례 개수 (가까움=min, 사거리 끝=max).
            int count = Mathf.Clamp(
                Mathf.RoundToInt(Mathf.Lerp(minEmojiCount, maxEmojiCount, Mathf.Clamp01(dist / range))),
                Mathf.Min(minEmojiCount, maxEmojiCount),
                Mathf.Max(minEmojiCount, maxEmojiCount));

            // 개수 맞추기.
            while (_stream.Count < count) _stream.Add(GetEmoji());
            while (_stream.Count > count) { ReturnEmoji(_stream[_stream.Count - 1]); _stream.RemoveAt(_stream.Count - 1); }

            // 전역 흐름 위상 진행.
            _flow = Mathf.Repeat(_flow + Time.deltaTime / Mathf.Max(0.01f, emojiTravelTime), 1f);

            // 균등 간격(i/n)으로 배치해 타워→적으로 흐름.
            int n = _stream.Count;
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.Repeat(i / (float)n + _flow, 1f);
                _stream[i].transform.position = Vector3.Lerp(a, b, t);
            }
        }

        private SpriteRenderer GetEmoji()
        {
            SpriteRenderer sr = _emojiPool.Count > 0 ? _emojiPool.Dequeue() : Instantiate(emojiPrefab, transform); // 타워 자식으로 → 판매 시 함께 제거
            sr.gameObject.SetActive(true);
            // 타워 스케일을 상쇄해 이모지 월드 크기를 emojiScale 로 유지(프리팹 시절 크기).
            Vector3 ls = transform.lossyScale;
            sr.transform.localScale = new Vector3(
                ls.x != 0f ? emojiScale / ls.x : emojiScale,
                ls.y != 0f ? emojiScale / ls.y : emojiScale,
                ls.z != 0f ? emojiScale / ls.z : emojiScale);
            if (emojiSprites != null && emojiSprites.Length > 0)
                sr.sprite = emojiSprites[Random.Range(0, emojiSprites.Length)];

            Color c = sr.color; c.a = 1f; sr.color = c; // 알파 리셋
            return sr;
        }

        private void ReturnEmoji(SpriteRenderer sr)
        {
            if (sr == null) return;
            sr.gameObject.SetActive(false);
            _emojiPool.Enqueue(sr);
        }

        private void ClearEmojiStream()
        {
            for (int i = 0; i < _stream.Count; i++) ReturnEmoji(_stream[i]);
            _stream.Clear();
        }

        private void PlayDamageSound()
        {
            if (damageSound == null) return;

            if (SfxManager.Instance != null)
                SfxManager.Instance.PlayOneShot(damageSound, damageVolume);
            else
                AudioSource.PlayClipAtPoint(damageSound, transform.position, damageVolume);
        }

        public string GetTooltipText() =>
            TowerTooltip.Format(towerName, description, upgradeLevel);

        // ISellableTower — 판매액은 업그레이드마다 +50.
        public int SellValue => TowerTooltip.SellValue(upgradeLevel);

        // IUpgradableTower — 판단·결제는 마스터가, 실행만 DoUpgrade.
        public bool CanUpgrade => upgradeLevel < TowerTooltip.MaxUpgradeLevel;
        public int NextUpgradeCost => TowerTooltip.UpgradeCost(upgradeLevel);

        // ILunchBuffable — 점심 상점: 최대 피해 +day*2.
        public TowerKind Kind => TowerKind.Chatty;
        public int LunchBuffCount => 1;
        public void ApplyLunchUpgrade(int variant, int day)
        {
            maxDps += day * 2;
        }

        /// <summary>결제 완료 후 실제 업그레이드 — 레벨 +1 후 효과 적용.</summary>
        public void DoUpgrade()
        {
            upgradeLevel++;
            ApplyUpgrade();
        }

        /// <summary>업그레이드마다 최대 피해(maxDps) +5.</summary>
        private void ApplyUpgrade()
        {
            maxDps += 5f; // 오래 붙잡았을 때의 최대 DPS +5
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, range);
        }
    }
}
