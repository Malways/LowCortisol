using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 스피커 타워. pulseInterval 마다 범위 안 모든 적에게 균일하게 스트레스를 준다. (거리 감쇠 없음)
    /// 펄스 타이밍에 맞춰 소리 파동 링이 반경 끝까지 퍼지며 페이드아웃한다.
    /// </summary>
    public class SpeakerTower2D : MonoBehaviour, ITooltipTarget, ITowerRange, ISellableTower, IUpgradableTower, ILunchBuffable
    {
        [Header("정보 (툴팁 표시)")]
        [Tooltip("타워 이름.")]
        [SerializeField] private string towerName = "스피커 타워";

        [Tooltip("타워 설명.")]
        [TextArea]
        [SerializeField] private string description = "주변 적에게 소음으로 스트레스를 준다.";

        [Header("업그레이드")]
        [Tooltip("업그레이드 단계 (기본 0).")]
        [SerializeField] private int upgradeLevel = 0;

        [Header("스트레스 펄스")]
        [Tooltip("효과 반경.")]
        [SerializeField] private float radius = 3f;

        [Tooltip("펄스 간격(초). 이 주기마다 스트레스를 준다.")]
        [SerializeField] private float pulseInterval = 1f;

        [Tooltip("펄스당 누적 스트레스량. 범위 내 모든 적에 동일하게 적용.")]
        [SerializeField] private float stressPerPulse = 5f;

        [Tooltip("적을 감지할 레이어.")]
        [SerializeField] private LayerMask enemyMask;

        [Header("소리 파동 링 (선택 — 자식 LineRenderer 연결)")]
        [Tooltip("파동으로 쓸 LineRenderer. 비우면 시각 효과 생략(스트레스는 정상).")]
        [SerializeField] private LineRenderer ringRenderer;

        [Tooltip("링을 그릴 분할 수.")]
        [SerializeField] private int ringSegments = 48;

        [Tooltip("파동 시작 색 (안쪽/막 방출).")]
        [SerializeField] private Color startColor = new Color(0.2f, 0.4f, 1f);

        [Tooltip("파동 끝 색 (바깥/사라질 때).")]
        [SerializeField] private Color endColor = Color.white;

        [Tooltip("파동 최대 불투명도 (방출 순간). 낮출수록 흐릿.")]
        [Range(0f, 1f)]
        [SerializeField] private float maxAlpha = 0.6f;

        // 씬에 존재하는 모든 스피커 타워. 카메라 오디오 등에서 순회에 사용.
        public static readonly List<SpeakerTower2D> All = new List<SpeakerTower2D>();

        private readonly Collider2D[] _buffer = new Collider2D[32];
        private readonly HashSet<EnemyStats> _hitThisPulse = new HashSet<EnemyStats>();
        private float _timer;
        private bool _soundedThisPulse; // 이번 펄스에 히트음을 이미 냈는지

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        // ITowerRange — 호버 시 공유 인디케이터가 이 값으로 원을 그린다.
        public float Range => radius;
        public Vector3 Center => transform.position;

        private void Awake()
        {
            if (ringRenderer != null)
            {
                ringRenderer.useWorldSpace = true; // 월드 좌표 — Transform 스케일 영향 안 받음
                ringRenderer.loop = true;
                ringRenderer.positionCount = ringSegments;
                SetRingRadius(0f);
                SetRingColor(1f); // k=1 → 완전 투명
            }
        }

        private void Update()
        {
            if (GameClock.AttacksPaused) return; // 점심·퇴근 후엔 동작 정지

            _timer += Time.deltaTime;
            if (_timer >= pulseInterval)
            {
                _timer -= pulseInterval;
                _hitThisPulse.Clear();      // 새 펄스 시작 — 다시 맞을 수 있게
                _soundedThisPulse = false;  // 사운드도 다시 1회 낼 수 있게
            }

            float k = Mathf.Clamp01(_timer / pulseInterval);
            float front = radius * k; // 파동의 현재 반경(front)

            // 파동 front 가 닿은 적에게 이번 펄스 스트레스를 1회 준다.
            // → 눈에 보이는 파동 범위 = 실제 피해 범위.
            ApplyWaveFront(front);

            if (ringRenderer != null)
            {
                SetRingRadius(front);
                SetRingColor(k); // 파랑→하양, 알파 감소
            }
        }

        /// <summary>파동 front 반경 안에 새로 들어온 적에게 균일하게 스트레스를 준다. (펄스당 1회)</summary>
        private void ApplyWaveFront(float front)
        {
            if (front <= 0f) return;

            int count = Physics2D.OverlapCircleNonAlloc(transform.position, front, _buffer, enemyMask);
            for (int i = 0; i < count; i++)
            {
                if (_buffer[i] == null) continue;
                EnemyStats stats = _buffer[i].GetComponentInParent<EnemyStats>();
                if (stats == null || stats.IsEnraged) continue;  // 분노해서 돌아가는 적은 무시
                if (_hitThisPulse.Add(stats))                    // 이번 펄스에 아직 안 맞은 적만
                {
                    // 이번 펄스의 첫 히트만 사운드, 나머지는 사운드 없이(번쩍임 유지) → 겹침 방지.
                    if (!_soundedThisPulse)
                    {
                        stats.AddStress(stressPerPulse);
                        _soundedThisPulse = true;
                    }
                    else
                    {
                        stats.AddStressNoSound(stressPerPulse);
                    }
                }
            }
        }

        private void SetRingRadius(float r)
        {
            Vector3 center = transform.position; // 감지(OverlapCircle)와 동일한 중심
            int n = ringRenderer.positionCount;
            for (int i = 0; i < n; i++)
            {
                float ang = i / (float)n * Mathf.PI * 2f;
                ringRenderer.SetPosition(i, center + new Vector3(Mathf.Cos(ang) * r, Mathf.Sin(ang) * r, 0f));
            }
        }

        /// <summary>진행도 k(0~1)에 따라 파랑→하양으로 보간하고 알파를 낮춘다.</summary>
        private void SetRingColor(float k)
        {
            // 색은 앞쪽 60%에서 흰색까지 먼저 도달(흰색이 보이도록), 알파는 전체에 걸쳐 감소.
            Color c = Color.Lerp(startColor, endColor, Mathf.Clamp01(k / 0.6f));
            c.a = (1f - k) * maxAlpha;
            ringRenderer.startColor = c;
            ringRenderer.endColor = c;
        }

        /// <summary>툴팁 표시용 텍스트 — 이름 + 설명.</summary>
        public string GetTooltipText() =>
            TowerTooltip.Format(towerName, description, upgradeLevel);

        // ISellableTower — 판매액은 업그레이드마다 +50.
        public int SellValue => TowerTooltip.SellValue(upgradeLevel);

        // IUpgradableTower — 판단·결제는 마스터가, 실행만 DoUpgrade.
        public bool CanUpgrade => upgradeLevel < TowerTooltip.MaxUpgradeLevel;
        public int NextUpgradeCost => TowerTooltip.UpgradeCost(upgradeLevel);

        // ILunchBuffable — 점심 상점: 피해 +day.
        public TowerKind Kind => TowerKind.Speaker;
        public int LunchBuffCount => 1;
        public void ApplyLunchUpgrade(int variant, int day)
        {
            stressPerPulse += day;
        }

        /// <summary>결제 완료 후 실제 업그레이드 — 레벨 +1 후 효과 적용.</summary>
        public void DoUpgrade()
        {
            upgradeLevel++;
            ApplyUpgrade();
        }

        /// <summary>업그레이드마다 효과 범위 +0.7.</summary>
        private void ApplyUpgrade()
        {
            radius += 0.7f; // 효과 반경 +0.7 (감지·파동 링 모두 반영)
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
