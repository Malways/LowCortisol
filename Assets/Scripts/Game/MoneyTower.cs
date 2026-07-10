using System.Collections;
using TMPro;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 돈 타워. 게임 시간으로 1시간이 지날 때마다 일정 금액을 GlobalGameOption 에 더한다.
    /// 획득 시 자식 TMP 로 "+금액" 을 잠깐 띄웠다 위로 떠오르며 사라지게 표시한다.
    /// </summary>
    public class MoneyTower : MonoBehaviour, ITooltipTarget, ISellableTower, IUpgradableTower, ILunchBuffable
    {
        [Header("정보 (툴팁 표시)")]
        [SerializeField] private string towerName = "경리부";
        [TextArea]
        [SerializeField] private string description = "시간이 지날수록 돈을 벌어들인다.";

        [Header("업그레이드")]
        [Tooltip("업그레이드 단계 (기본 0).")]
        [SerializeField] private int upgradeLevel = 0;

        [Header("수익")]
        [Tooltip("게임 1시간마다 얻는 돈.")]
        [SerializeField] private int moneyPerHour = 50;

        [Tooltip("시간을 읽어올 시계. 비우면 씬에서 찾는다.")]
        [SerializeField] private GameClock clock;

        [Header("획득 표시 (자식 TMP)")]
        [Tooltip("\"+금액\"을 표시할 TextMeshPro.")]
        [SerializeField] private TMP_Text creditLabel;

        [Tooltip("표시 지속 시간(초).")]
        [SerializeField] private float floatDuration = 1f;

        [Tooltip("떠오르는 높이(월드 단위).")]
        [SerializeField] private float floatRise = 0.5f;

        [Tooltip("표시 시작 색 (초록).")]
        [SerializeField] private Color startColor = new Color(0.3f, 1f, 0.4f);

        [Tooltip("표시 끝 색 (하양).")]
        [SerializeField] private Color endColor = Color.white;

        private int _lastHour;
        private bool _initialized;
        private Vector3 _labelBasePos;
        private Coroutine _creditRoutine;

        private void Awake()
        {
            if (clock == null) clock = FindObjectOfType<GameClock>();

            if (creditLabel != null)
            {
                _labelBasePos = creditLabel.transform.localPosition;
                creditLabel.alpha = 0f;
            }
        }

        private void Update()
        {
            if (clock == null) return;

            // 첫 프레임엔 시계가 확실히 초기화된 뒤 기준 시각만 잡는다. (실행 순서 무관)
            if (!_initialized)
            {
                _lastHour = clock.Hour;
                _initialized = true;
                return;
            }

            int h = clock.Hour;
            if (h > _lastHour)
            {
                int hours = h - _lastHour; // 여러 시간이 한 번에 지났으면 그만큼
                Gain(hours * moneyPerHour);
                _lastHour = h;
            }
            else if (h < _lastHour)
            {
                _lastHour = h; // 새 날(18→09) — 보상 없이 기준만 리셋
            }
        }

        private void Gain(int amount)
        {
            if (GlobalGameOption.Instance != null)
                GlobalGameOption.Instance.AddMoney(amount);

            if (creditLabel != null)
            {
                if (_creditRoutine != null) StopCoroutine(_creditRoutine);
                _creditRoutine = StartCoroutine(ShowCredit(amount));
            }
        }

        private IEnumerator ShowCredit(int amount)
        {
            creditLabel.text = $"+{amount}";

            float t = 0f;
            while (t < floatDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / floatDuration);
                creditLabel.transform.localPosition = _labelBasePos + Vector3.up * (floatRise * k);

                // 초록 → 하양으로 변하며 떠오르다 사라짐.
                Color c = Color.Lerp(startColor, endColor, k);
                c.a = 1f - k;
                creditLabel.color = c;

                yield return null;
            }

            creditLabel.alpha = 0f;
            creditLabel.transform.localPosition = _labelBasePos;
            _creditRoutine = null;
        }

        public string GetTooltipText() =>
            TowerTooltip.Format(towerName, description, upgradeLevel);

        // ISellableTower — 판매액은 업그레이드마다 +50.
        public int SellValue => TowerTooltip.SellValue(upgradeLevel);

        // IUpgradableTower — 판단·결제는 마스터가, 실행만 DoUpgrade.
        public bool CanUpgrade => upgradeLevel < TowerTooltip.MaxUpgradeLevel;
        public int NextUpgradeCost => TowerTooltip.UpgradeCost(upgradeLevel);

        // ILunchBuffable — 점심 상점: 시간당 수익 +day*5.
        public TowerKind Kind => TowerKind.Money;
        public int LunchBuffCount => 1;
        public void ApplyLunchUpgrade(int variant, int day)
        {
            moneyPerHour += day * 5;
        }

        /// <summary>결제 완료 후 실제 업그레이드 — 레벨 +1 후 효과 적용.</summary>
        public void DoUpgrade()
        {
            upgradeLevel++;
            ApplyUpgrade();
        }

        /// <summary>업그레이드마다 시간당 수익 +20.</summary>
        private void ApplyUpgrade()
        {
            moneyPerHour += 20; // 게임 1시간당 버는 돈 +20
        }
    }
}
