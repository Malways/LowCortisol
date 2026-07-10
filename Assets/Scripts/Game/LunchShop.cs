using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// 점심시간에 열리는 옵션 상점. 현재 필드에 있는 타워 중 무작위 3개를 옵션으로 띄운다.
    /// 각 옵션은 Day×500G 를 지불하면 그 타워를 종류별 버프(+Day 계열)로 강화한다.
    /// 옵션 문구는 코드에서 종류별로 직접 생성한다. (TowerPurchaseMaster 와 비슷한 구조)
    /// onLunch 에 열고 onAfternoon 에 닫는다.
    /// </summary>
    public class LunchShop : MonoBehaviour
    {
        public static LunchShop Instance { get; private set; }

        /// <summary>상점이 열려 있는지 (다른 클릭 처리에서 참고).</summary>
        public static bool IsOpen { get; private set; }

        [Tooltip("구매 선택 창 루트 (열고 닫을 오브젝트).")]
        [SerializeField] private GameObject panel;

        [Tooltip("옵션 3개의 버튼.")]
        [SerializeField] private Button[] optionButtons = new Button[3];

        [Tooltip("옵션 3개의 제목(타워 이름) 텍스트. 예: \"결재\".")]
        [SerializeField] private TMP_Text[] optionHeaders = new TMP_Text[3];

        [Tooltip("옵션 3개의 내용(버프 설명) 텍스트. 비우면 각 버튼의 자식 TMP 를 자동 사용.")]
        [SerializeField] private TMP_Text[] optionLabels = new TMP_Text[3];

        [Tooltip("옵션 3개의 가격 텍스트. 예: \"1000G\".")]
        [SerializeField] private TMP_Text[] optionGoldDescs = new TMP_Text[3];

        [Tooltip("닫기 버튼 (선택). 패널과 함께 켜지고 꺼진다.")]
        [SerializeField] private Button closeButton;

        [Tooltip("시각/Day 를 읽어올 시계. 비우면 씬에서 찾음.")]
        [SerializeField] private GameClock clock;

        [Header("옵션 1개당 가격 = Day × 이 값")]
        [SerializeField] private int pricePerDay = 500;

        [Tooltip("구매 흐름 디버그 로그 출력.")]
        [SerializeField] private bool debugLog = true;

        [Header("돈 부족 피드백")]
        [SerializeField] private Color insufficientColor = Color.red;
        [SerializeField] private float flashDuration = 0.25f;

        [Header("구매 완료 표시")]
        [Tooltip("구매한 버튼의 색 (Color Tint 의 Disabled 색으로 설정됨).")]
        [SerializeField] private Color purchasedColor = new Color(0.5f, 0.7f, 0.5f, 1f);

        /// <summary>옵션 하나 = (타워, 그 타워의 버프 variant).</summary>
        private struct Option
        {
            public ILunchBuffable Tower;
            public int Variant;
            public Option(ILunchBuffable tower, int variant) { Tower = tower; Variant = variant; }
        }

        private readonly List<Option> _options = new List<Option>();
        private readonly HashSet<int> _purchased = new HashSet<int>(); // 이미 산 옵션 인덱스
        private int _day = 1;   // 이번 점심의 Day (가격·효과 기준)
        private int _price = 500;
        private readonly HashSet<Image> _flashing = new HashSet<Image>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (clock == null) clock = FindObjectOfType<GameClock>();

            // 버튼 클릭 → Purchase(i). 라벨 자동 연결.
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int idx = i;
                if (optionButtons[i] != null)
                    optionButtons[i].onClick.AddListener(() => Purchase(idx));
                if (optionLabels[i] == null && optionButtons[i] != null)
                    optionLabels[i] = optionButtons[i].GetComponentInChildren<TMP_Text>();
            }

            if (closeButton != null) closeButton.onClick.AddListener(Close);

            SetOpen(false);
        }

        private void OnEnable()
        {
            if (clock == null) return;
            clock.onLunch.AddListener(Open);
            clock.onAfternoon.AddListener(Close); // 점심 종료 시 닫힘
            clock.onDayEnded.AddListener(Close);  // 안전장치
        }

        private void OnDisable()
        {
            if (clock == null) return;
            clock.onLunch.RemoveListener(Open);
            clock.onAfternoon.RemoveListener(Close);
            clock.onDayEnded.RemoveListener(Close);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>점심 시작 — 필드 타워 무작위 3개를 옵션으로 띄운다.</summary>
        public void Open()
        {
            _day = clock != null ? clock.Day : 1;
            _price = _day * pricePerDay;

            // 필드 타워의 (타워, 버프 variant) 조합을 모두 모아 섞고 최대 3개 선택.
            _options.Clear();
            _purchased.Clear();
            List<Option> all = new List<Option>();
            foreach (ILunchBuffable t in FindFieldBuffables())
                for (int v = 0; v < t.LunchBuffCount; v++)
                    all.Add(new Option(t, v));
            Shuffle(all);
            for (int i = 0; i < all.Count && _options.Count < optionButtons.Length; i++)
                _options.Add(all[i]);

            // 버튼 세팅: 옵션 있으면 문구 표시·활성, 없으면 숨김.
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] == null) continue;

                bool has = i < _options.Count;
                optionButtons[i].gameObject.SetActive(has);
                if (has)
                {
                    optionButtons[i].interactable = true;
                    Option opt = _options[i];
                    TowerKind kind = opt.Tower.Kind;
                    if (optionHeaders[i] != null)   optionHeaders[i].text   = TowerName(kind);
                    if (optionLabels[i] != null)    optionLabels[i].text    = BuffDetail(kind, opt.Variant, _day);
                    if (optionGoldDescs[i] != null) optionGoldDescs[i].text = $"{_price}G";
                }
            }

            SetOpen(_options.Count > 0);
        }

        /// <summary>점심 종료 — 상점 닫기.</summary>
        public void Close()
        {
            _options.Clear();
            SetOpen(false);
        }

        private void SetOpen(bool on)
        {
            IsOpen = on;
            if (panel != null) panel.SetActive(on);
            if (closeButton != null) closeButton.gameObject.SetActive(on); // 패널과 함께 토글
        }

        /// <summary>index 옵션 구매 — 결제 후 해당 타워 강화. 부족하면 버튼 빨강.</summary>
        private void Purchase(int index)
        {
            if (debugLog) Debug.Log($"[LunchShop] 버튼 {index} 클릭 (옵션 수 {_options.Count})");

            // 클릭한 버튼이 눌린(선택된) 상태로 남지 않게 선택 해제.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

            if (index < 0 || index >= _options.Count) return;
            if (_purchased.Contains(index)) return; // 이미 산 옵션 (지연 비활성 사이 재클릭 방지)

            Option opt = _options[index];
            MonoBehaviour mb = opt.Tower as MonoBehaviour;
            if (mb == null)
            {
                if (debugLog) Debug.LogWarning("[LunchShop] 대상 타워가 없음(이미 판매/파괴됨).");
                return;
            }

            // 결제.
            if (GlobalGameOption.Instance != null && !GlobalGameOption.Instance.SpendMoney(_price))
            {
                if (debugLog) Debug.Log($"[LunchShop] 돈 부족 — {_price}G 필요.");
                if (index < optionButtons.Length) FlashRed(optionButtons[index]);
                return;
            }

            opt.Tower.ApplyLunchUpgrade(opt.Variant, _day);
            _purchased.Add(index);
            if (debugLog) Debug.Log($"[LunchShop] {TowerName(opt.Tower.Kind)} 강화 — {BuffDetail(opt.Tower.Kind, opt.Variant, _day)} (-{_price}G)");

            // 한 번 산 옵션은 색을 바꾸고 비활성 (중복 구매 방지).
            // onClick 안에서 바로 처리하면 버튼이 Pressed 로 굳으므로 다음 프레임에 처리.
            if (index < optionButtons.Length && optionButtons[index] != null)
                StartCoroutine(MarkPurchasedNextFrame(optionButtons[index]));
        }

        /// <summary>다음 프레임에 버튼을 "구매완료" 색으로 바꾸고 비활성화.
        /// Color Tint 의 Disabled 색을 purchasedColor 로 설정해, 비활성 상태가 눌림색이 아니라 구매완료 색으로 보이게 한다.</summary>
        private IEnumerator MarkPurchasedNextFrame(Button button)
        {
            yield return null;
            if (button == null) yield break;

            ColorBlock cb = button.colors;
            cb.disabledColor = purchasedColor; // 비활성 시 이 색으로 칠해짐
            button.colors = cb;
            button.interactable = false;
        }

        /// <summary>종류별 타워 이름(제목).</summary>
        private static string TowerName(TowerKind kind)
        {
            switch (kind)
            {
                case TowerKind.Normal:     return "모범 직원";
                case TowerKind.Speaker:    return "밴드맨";
                case TowerKind.Lure:       return "홀로그램";
                case TowerKind.Humid:      return "가습기";
                case TowerKind.PaperPlane: return "종이비행기";
                case TowerKind.SendHelp:   return "낙하산 직원";
                case TowerKind.Chatty:     return "핵인싸";
                case TowerKind.Money:      return "컴퓨터";
                default:                   return "타워";
            }
        }

        /// <summary>종류·variant 별 버프 설명을 코드에서 직접 생성. (Day 비례 값 포함)</summary>
        private static string BuffDetail(TowerKind kind, int variant, int day)
        {
            switch (kind)
            {
                case TowerKind.Normal:     return variant == 0 ? $"탄환 +{day}" : $"피해 +{day}";
                case TowerKind.Speaker:    return $"피해 +{day}";
                case TowerKind.Lure:       return $"범위 +{day}";
                case TowerKind.Humid:      return $"발동 분모 -{day * 5}";
                case TowerKind.PaperPlane: return variant == 0 ? $"피해 +{day}" : $"비행기 +{day}";
                case TowerKind.SendHelp:   return $"최대 인원 +{day}";
                case TowerKind.Chatty:     return $"최대 피해 +{day * 2}";
                case TowerKind.Money:      return $"시간당 수익 +{day * 5}";
                default:                   return "강화";
            }
        }

        private static List<ILunchBuffable> FindFieldBuffables()
        {
            var result = new List<ILunchBuffable>();
            MonoBehaviour[] all = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            foreach (MonoBehaviour mb in all)
                if (mb is ILunchBuffable b) result.Add(b);
            return result;
        }

        private static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // --- 돈 부족 시 버튼 빨강 깜빡 ---

        private void FlashRed(Button button)
        {
            if (button == null) return;
            Image img = button.image != null ? button.image : button.GetComponent<Image>();
            if (img == null || _flashing.Contains(img)) return;
            StartCoroutine(FlashRoutine(img));
        }

        private IEnumerator FlashRoutine(Image img)
        {
            _flashing.Add(img);
            Color original = img.color;
            img.color = insufficientColor;
            yield return new WaitForSecondsRealtime(flashDuration);
            if (img != null) img.color = original;
            _flashing.Remove(img);
        }
    }
}
