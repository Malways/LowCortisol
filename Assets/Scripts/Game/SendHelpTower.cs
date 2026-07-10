using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 도움 요청 타워. 0.5초마다 전후좌우 4방향으로 레이캐스트해서 닿은 "부장" 에게만 확률 판정을 한다.
    /// 10% 적중 시 그 부장을 help 상태로 만든다(벽에 닿을 때까지 타워로 이동 → 붙잡혀 스턴).
    /// 4개의 레이는 LineRenderer 로 항상 보인다. (길이 2)
    /// </summary>
    public class SendHelpTower : MonoBehaviour, ITooltipTarget, ITowerRange, ICrossRange, ISellableTower, IUpgradableTower, ILunchBuffable
    {
        [Header("정보 (툴팁 표시)")]
        [SerializeField] private string towerName = "지원 요청기";
        [TextArea]
        [SerializeField] private string description = "지나가는 부장을 붙잡아 5초간 발을 묶는다.";

        [Header("업그레이드")]
        [Tooltip("업그레이드 단계 (기본 0).")]
        [SerializeField] private int upgradeLevel = 0;

        [Header("판정")]
        [Tooltip("판정 주기(초).")]
        [SerializeField] private float interval = 0.5f;

        [Tooltip("레이 길이.")]
        [SerializeField] private float rayLength = 2f;

        [Tooltip("적중 확률 (0~1).")]
        [Range(0f, 1f)]
        [SerializeField] private float chance = 0.1f;

        [Tooltip("적을 감지할 레이어.")]
        [SerializeField] private LayerMask enemyMask;

        [Tooltip("이 호칭만 대상으로 한다.")]
        [SerializeField] private string targetTitle = "부장";

        [Tooltip("동시에 붙잡아둘 수 있는 최대 인원.")]
        [SerializeField] private int maxAttached = 5;

        [Header("사운드")]
        [Tooltip("help 상태로 만들 때 재생할 사운드.")]
        [SerializeField] private AudioClip helpSound;

        [Range(0f, 1f)]
        [SerializeField] private float helpVolume = 0.6f;

        [Header("붙잡음 링 (노란 확산 원 — 부장을 데려올 때만)")]
        [Tooltip("확산 원으로 쓸 LineRenderer. 비우면 생략.")]
        [SerializeField] private LineRenderer pulseRing;

        [SerializeField] private int ringSegments = 40;
        [SerializeField] private Color ringColor = new Color(1f, 0.9f, 0.2f, 1f);

        [Range(0f, 1f)]
        [SerializeField] private float ringMaxAlpha = 0.6f;

        [Tooltip("원이 한 번 퍼지는 시간(초).")]
        [SerializeField] private float ringDuration = 0.5f;

        [Header("레이 표시 (LineRenderer)")]
        [Tooltip("4방향 레이를 그릴 LineRenderer. 비우면 시각 생략(판정은 정상).")]
        [SerializeField] private LineRenderer rayRenderer;

        [SerializeField] private Color rayColor = new Color(1f, 0.9f, 0.2f, 0.7f);

        private static readonly Vector2[] Dirs =
        {
            Vector2.up, Vector2.down, Vector2.left, Vector2.right
        };

        private readonly RaycastHit2D[] _hits = new RaycastHit2D[8];
        private readonly List<EnemySteering2D> _attached = new List<EnemySteering2D>();
        private float _timer;
        private float _ringElapsed;
        private bool _ringActive;

        // ITowerRange — 호버 사거리 표시 (레이 길이 반경의 원).
        public float Range => rayLength;
        public Vector3 Center => transform.position;

        private void Awake()
        {
            SetupRayRenderer();
            if (pulseRing != null)
            {
                pulseRing.useWorldSpace = true;
                pulseRing.loop = true;
                pulseRing.positionCount = ringSegments;
                pulseRing.enabled = false; // 붙잡을 때만 표시
            }
        }

        private void Update()
        {
            DrawRays();
            UpdatePulseRing(); // 붙잡음 링 애니메이션 (활성일 때만)

            if (GameClock.AttacksPaused) return; // 점심·퇴근 후엔 쉼

            _timer += Time.deltaTime;
            if (_timer >= interval)
            {
                _timer -= interval;
                Probe();
            }
        }

        /// <summary>부장을 붙잡았을 때 노란 원 확산 시작.</summary>
        private void TriggerRing()
        {
            if (pulseRing == null) return;
            _ringElapsed = 0f;
            _ringActive = true;
            pulseRing.enabled = true;
        }

        private void UpdatePulseRing()
        {
            if (!_ringActive || pulseRing == null) return;

            _ringElapsed += Time.deltaTime;
            float k = Mathf.Clamp01(_ringElapsed / ringDuration); // 0=방출 ~ 1=최대
            SetRingRadius(rayLength * k);

            Color c = ringColor;
            c.a = (1f - k) * ringMaxAlpha; // 퍼질수록 투명
            pulseRing.startColor = c;
            pulseRing.endColor = c;

            if (k >= 1f)
            {
                _ringActive = false;
                pulseRing.enabled = false;
            }
        }

        private void SetRingRadius(float r)
        {
            Vector3 center = transform.position;
            int n = pulseRing.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                pulseRing.SetPosition(i, center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
        }

        private void Probe()
        {
            // 붙어있는 인원 갱신 — 파괴되었거나 도움이 끝난(HelpSource 가 이 타워가 아닌) 적 제거.
            _attached.RemoveAll(e => e == null || !ReferenceEquals(e.HelpSource, this));
            if (_attached.Count >= maxAttached) return; // 정원 다 참

            Vector2 origin = transform.position;
            foreach (Vector2 dir in Dirs)
            {
                int count = Physics2D.RaycastNonAlloc(origin, dir, _hits, rayLength, enemyMask);
                for (int i = 0; i < count; i++)
                {
                    Collider2D col = _hits[i].collider;
                    if (col == null) continue;

                    var stats = col.GetComponentInParent<EnemyStats>();
                    if (stats == null || stats.Title != targetTitle) continue; // 부장만

                    var enemy = col.GetComponentInParent<EnemySteering2D>();
                    if (enemy == null || !enemy.CanBeHelped(this)) continue; // 이 타워 기준 + 타워별 1회

                    if (Random.value <= chance)
                    {
                        // 타워 ±0.3 산개 → 여러 부장이 한 점에 겹치지 않고 퍼진다.
                        Vector2 target = (Vector2)transform.position + Random.insideUnitCircle * 0.3f;
                        enemy.ApplyHelp(target, this);
                        _attached.Add(enemy);
                        PlayHelpSound(); // 붙잡음 사운드
                        TriggerRing();   // 노란 원 확산

                        if (_attached.Count >= maxAttached) return; // 정원 도달 → 중단
                    }
                }
            }
        }

        // --- 레이 시각화 (원점↔끝 반복 패턴으로 4개 광선을 한 LineRenderer에) ---

        private void SetupRayRenderer()
        {
            if (rayRenderer == null) return;
            rayRenderer.useWorldSpace = true;
            rayRenderer.loop = false;
            rayRenderer.positionCount = Dirs.Length * 2;
            rayRenderer.startColor = rayColor;
            rayRenderer.endColor = rayColor;
        }

        private void DrawRays()
        {
            if (rayRenderer == null) return;
            Vector3 origin = transform.position;
            for (int i = 0; i < Dirs.Length; i++)
            {
                rayRenderer.SetPosition(i * 2, origin);
                rayRenderer.SetPosition(i * 2 + 1, origin + (Vector3)(Dirs[i] * rayLength));
            }
        }

        private void PlayHelpSound()
        {
            if (helpSound == null) return;

            if (SfxManager.Instance != null)
                SfxManager.Instance.PlayOneShot(helpSound, helpVolume);
            else
                AudioSource.PlayClipAtPoint(helpSound, transform.position, helpVolume);
        }

        public string GetTooltipText() =>
            TowerTooltip.Format(towerName, description, upgradeLevel);

        // ISellableTower — 판매액은 업그레이드마다 +50.
        public int SellValue => TowerTooltip.SellValue(upgradeLevel);

        // IUpgradableTower — 판단·결제는 마스터가, 실행만 DoUpgrade.
        public bool CanUpgrade => upgradeLevel < TowerTooltip.MaxUpgradeLevel;
        public int NextUpgradeCost => TowerTooltip.UpgradeCost(upgradeLevel);

        // ILunchBuffable — 점심 상점: 최대 인원 +day.
        public TowerKind Kind => TowerKind.SendHelp;
        public int LunchBuffCount => 1;
        public void ApplyLunchUpgrade(int variant, int day)
        {
            maxAttached += day;
        }

        /// <summary>결제 완료 후 실제 업그레이드 — 레벨 +1 후 효과 적용.</summary>
        public void DoUpgrade()
        {
            upgradeLevel++;
            ApplyUpgrade();
        }

        /// <summary>업그레이드마다 한 번에 붙잡는 최대 인원 +1.</summary>
        private void ApplyUpgrade()
        {
            maxAttached += 1; // 동시에 도움 요청해 묶는 정원 +1
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            foreach (Vector2 dir in Dirs)
                Gizmos.DrawLine(transform.position, transform.position + (Vector3)(dir * rayLength));
        }
    }
}
