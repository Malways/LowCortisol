using UnityEngine;

namespace Game
{
    /// <summary>
    /// 유인 홀로그램 타워. interval 마다 반경 내 모든 적에게 lureChance 확률로 유인(Lured)을 부여한다.
    /// 유인된 적은 웨이포인트 대신 이 타워 방향으로 이동하다 벽에 닿으면 풀린다. (한 번 걸린 적은 재유인 안 됨)
    /// 펄스 타이밍에 맞춰 홀로그램 링이 반경 끝까지 퍼지며 페이드아웃한다.
    /// </summary>
    public class LureTowerHolo : MonoBehaviour, ITooltipTarget, ITowerRange, ISellableTower, IUpgradableTower, ILunchBuffable
    {
        [Header("정보 (툴팁 표시)")]
        [SerializeField] private string towerName = "유인 홀로그램";
        [TextArea]
        [SerializeField] private string description = "주변 적을 확률적으로 홀로그램 쪽으로 꾀어낸다.";

        [Header("업그레이드")]
        [Tooltip("업그레이드 단계 (기본 0).")]
        [SerializeField] private int upgradeLevel = 0;

        [Header("유인")]
        [Tooltip("유인 반경.")]
        [SerializeField] private float radius = 4f;

        [Tooltip("유인 시도 주기(초).")]
        [SerializeField] private float interval = 1f;

        [Tooltip("한 번의 시도에서 각 적이 유인될 확률 (0~1).")]
        [Range(0f, 1f)]
        [SerializeField] private float lureChance = 0.1f;

        [Tooltip("적을 감지할 레이어.")]
        [SerializeField] private LayerMask enemyMask;

        [Header("홀로그램 링 (선택 — 자식 LineRenderer 연결)")]
        [Tooltip("파동으로 쓸 LineRenderer. 비우면 시각 효과 생략(유인은 정상).")]
        [SerializeField] private LineRenderer ringRenderer;

        [SerializeField] private int ringSegments = 48;

        [Tooltip("파동 시작 색 (안쪽/막 방출).")]
        [SerializeField] private Color startColor = new Color(0.2f, 0.7f, 1f);

        [Tooltip("파동 끝 색 (바깥/사라질 때).")]
        [SerializeField] private Color endColor = new Color(0.6f, 0.9f, 1f);

        [Tooltip("파동 최대 불투명도.")]
        [Range(0f, 1f)]
        [SerializeField] private float maxAlpha = 0.5f;

        private readonly Collider2D[] _buffer = new Collider2D[64];
        private float _timer;

        // ITowerRange — 호버 사거리 표시.
        public float Range => radius;
        public Vector3 Center => transform.position;

        private void Awake()
        {
            if (ringRenderer != null)
            {
                ringRenderer.useWorldSpace = true;
                ringRenderer.loop = true;
                ringRenderer.positionCount = ringSegments;
                SetRingRadius(0f);
                SetRingColor(1f); // 완전 투명
            }
        }

        private void Update()
        {
            if (GameClock.AttacksPaused) return; // 점심·퇴근 후엔 쉼

            _timer += Time.deltaTime;
            if (_timer >= interval)
            {
                _timer -= interval;
                TryLure();
            }

            // 홀로그램 링: 펄스 직후 작게 시작해 반경 끝까지 커지며 페이드아웃.
            if (ringRenderer != null)
            {
                float k = Mathf.Clamp01(_timer / interval);
                SetRingRadius(radius * k);
                SetRingColor(k);
            }
        }

        private void TryLure()
        {
            int count = Physics2D.OverlapCircleNonAlloc(transform.position, radius, _buffer, enemyMask);
            for (int i = 0; i < count; i++)
            {
                if (_buffer[i] == null) continue;
                EnemySteering2D enemy = _buffer[i].GetComponentInParent<EnemySteering2D>();
                if (enemy == null || !enemy.CanBeLured(this)) continue; // 이 타워 기준으로 판정

                if (Random.value <= lureChance)
                    enemy.ApplyLure(transform.position, this); // 타워 방향으로 유인 (source = 이 타워)
            }
        }

        private void SetRingRadius(float r)
        {
            Vector3 center = transform.position;
            int n = ringRenderer.positionCount;
            for (int i = 0; i < n; i++)
            {
                float ang = i / (float)n * Mathf.PI * 2f;
                ringRenderer.SetPosition(i, center + new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, 0f));
            }
        }

        /// <summary>진행도 k(0~1)에 따라 색을 보간하고 알파를 낮춘다.</summary>
        private void SetRingColor(float k)
        {
            Color c = Color.Lerp(startColor, endColor, Mathf.Clamp01(k / 0.6f));
            c.a = (1f - k) * maxAlpha;
            ringRenderer.startColor = c;
            ringRenderer.endColor = c;
        }

        public string GetTooltipText() =>
            TowerTooltip.Format(towerName, description, upgradeLevel);

        // ISellableTower — 판매액은 업그레이드마다 +50.
        public int SellValue => TowerTooltip.SellValue(upgradeLevel);

        // IUpgradableTower — 판단·결제는 마스터가, 실행만 DoUpgrade.
        public bool CanUpgrade => upgradeLevel < TowerTooltip.MaxUpgradeLevel;
        public int NextUpgradeCost => TowerTooltip.UpgradeCost(upgradeLevel);

        // ILunchBuffable — 점심 상점: 범위 +day.
        public TowerKind Kind => TowerKind.Lure;
        public int LunchBuffCount => 1;
        public void ApplyLunchUpgrade(int variant, int day)
        {
            radius += day;
        }

        /// <summary>결제 완료 후 실제 업그레이드 — 레벨 +1 후 효과 적용.</summary>
        public void DoUpgrade()
        {
            upgradeLevel++;
            ApplyUpgrade();
        }

        /// <summary>업그레이드마다 유인 범위 +0.5.</summary>
        private void ApplyUpgrade()
        {
            radius += 0.5f; // 유인 반경 +0.5 (감지·호버 원·시각 링 모두 반영)
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
