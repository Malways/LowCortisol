using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// 타워 구매 UI 관리자. TowerBase 가 열어달라고 하면 8개 버튼의 선택 창을 띄운다.
    /// 버튼을 누르면 돈을 차감하고 해당 위치에 타워를 생성한 뒤 슬롯(TowerBase)을 삭제한다.
    /// </summary>
    public class TowerPurchaseMaster : MonoBehaviour
    {
        public static TowerPurchaseMaster Instance { get; private set; }

        [System.Serializable]
        public class TowerOption
        {
            [Tooltip("버튼에 표시할 이름 (선택 — 버튼 텍스트 자동 세팅용).")]
            public string label;

            [Tooltip("생성할 타워 프리팹.")]
            public GameObject towerPrefab;

            [Tooltip("구매 가격(G).")]
            public int price;

            [Tooltip("이 옵션의 버튼.")]
            public Button button;
        }

        [Tooltip("구매 선택 창 루트 (열고 닫을 오브젝트).")]
        [SerializeField] private GameObject panel;

        [Tooltip("타워 8종 옵션.")]
        [SerializeField] private TowerOption[] options = new TowerOption[8];

        [Tooltip("취소 버튼 (선택).")]
        [SerializeField] private Button closeButton;

        [Header("슬롯 클릭 감지 (OverlapPoint — UI 가 가려도 동작)")]
        [Tooltip("슬롯 감지에 쓸 카메라. 비우면 Camera.main.")]
        [SerializeField] private Camera worldCamera;

        [Tooltip("슬롯(TowerBase)·배치된 타워를 감지할 레이어 (Tower 등).")]
        [SerializeField] private LayerMask slotMask = ~0;

        [Tooltip("클릭 흐름 디버그 로그 출력.")]
        [SerializeField] private bool debugLog = true;

        [Header("타워 판매 (배치된 타워 우클릭)")]
        [Tooltip("판매 시 그 자리에 복원할 TowerBase 슬롯 프리팹.")]
        [SerializeField] private GameObject towerBasePrefab;

        [Header("돈 부족 피드백")]
        [Tooltip("돈이 부족할 때 버튼을 잠깐 물들일 색.")]
        [SerializeField] private Color insufficientColor = Color.red;

        [Tooltip("빨강 유지 시간(초).")]
        [SerializeField] private float flashDuration = 0.25f;

        private TowerBase _slot; // 현재 구매 대상 슬롯
        private readonly HashSet<Image> _flashing = new HashSet<Image>(); // 중복 깜빡 방지

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            for (int i = 0; i < options.Length; i++)
            {
                int idx = i; // 클로저 캡처
                TowerOption opt = options[i];
                if (opt.button != null)
                    opt.button.onClick.AddListener(() => Purchase(idx));
                // 버튼 텍스트는 인스펙터에서 직접 설정 — 코드로 덮어쓰지 않음.
            }

            if (closeButton != null) closeButton.onClick.AddListener(Close);
            SetWindow(false);
        }

        /// <summary>구매창 요소(그리드 패널 + 별도 Close 버튼)를 함께 켜고 끈다.</summary>
        private void SetWindow(bool on)
        {
            if (panel != null) panel.SetActive(on);
            if (closeButton != null) closeButton.gameObject.SetActive(on);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            bool left = Input.GetMouseButtonDown(0);   // 좌클릭 = 슬롯 구매창
            bool right = Input.GetMouseButtonDown(1);  // 우클릭 = 타워 판매
            if (!left && !right) return;
            // 창이 이미 열려 있으면 창 조작 중 → 월드 클릭 무시(버튼과 충돌 방지).
            if (panel != null && panel.activeSelf) return;
            if (LunchShop.IsOpen) return; // 점심 상점 중엔 타워 클릭 차단

            Camera cam = worldCamera != null ? worldCamera : Camera.main;
            if (cam == null)
            {
                if (debugLog) Debug.LogWarning("[TowerPurchase] 카메라 없음 (worldCamera 비었고 Camera.main 도 null).");
                return;
            }

            Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);
            Collider2D hit = Physics2D.OverlapPoint(world, slotMask);

            if (left)
            {
                // 좌클릭: 빈 슬롯이면 구매창, 배치된 타워면 업그레이드.
                TowerBase slot = hit != null ? hit.GetComponentInParent<TowerBase>() : null;
                if (debugLog)
                    Debug.Log($"[TowerPurchase] 좌클릭 @ {world} | hit={(hit != null ? hit.name : "없음")} | slot={(slot != null ? slot.name : "없음")}");

                if (slot != null)
                {
                    Open(slot);
                }
                else
                {
                    IUpgradableTower up = hit != null ? hit.GetComponentInParent<IUpgradableTower>() : null;
                    if (up != null && up.CanUpgrade)
                    {
                        int cost = up.NextUpgradeCost;
                        bool paid = GlobalGameOption.Instance == null || GlobalGameOption.Instance.SpendMoney(cost);
                        if (paid)
                        {
                            up.DoUpgrade();
                            if (debugLog) Debug.Log($"[TowerPurchase] 업그레이드 — {cost}G 소모");
                        }
                        else
                        {
                            // 돈 부족 → 툴팁 빨강 플래시.
                            if (debugLog) Debug.Log($"[TowerPurchase] 업그레이드 실패 — {cost}G 부족");
                            if (Tooltip.Instance != null) Tooltip.Instance.FlashRed();
                        }
                    }
                }
            }
            else // right
            {
                // 우클릭: 배치된 타워면 판매.
                ISellableTower tower = hit != null ? hit.GetComponentInParent<ISellableTower>() : null;
                if (debugLog)
                    Debug.Log($"[TowerPurchase] 우클릭 @ {world} | hit={(hit != null ? hit.name : "없음")} | tower={(tower != null ? (tower as MonoBehaviour).name : "없음")}");
                if (tower != null) SellTower(tower);
            }
        }

        /// <summary>배치된 타워를 판매 — 그 자리에 TowerBase 복원, 환급, 타워와 자식(풀 오브젝트 전체) 제거.</summary>
        private void SellTower(ISellableTower tower)
        {
            MonoBehaviour mb = tower as MonoBehaviour;
            if (mb == null) return;

            Vector3 pos = mb.transform.position;
            int refund = tower.SellValue; // 업그레이드 레벨만큼 오른 판매액

            // 그 자리에 슬롯 복원.
            if (towerBasePrefab != null)
                Instantiate(towerBasePrefab, pos, Quaternion.identity);

            // 환급.
            if (GlobalGameOption.Instance != null)
                GlobalGameOption.Instance.AddMoney(refund);

            if (debugLog)
                Debug.Log($"[TowerPurchase] 타워 판매 — {mb.name} 제거, +{refund}G");

            // 타워 + 자식(풀 오브젝트: 문서/이모지/비행기 등) 전부 제거.
            Destroy(mb.gameObject);
        }

        /// <summary>슬롯이 호출 — 그 슬롯을 대상으로 구매창을 연다.</summary>
        public void Open(TowerBase slot)
        {
            _slot = slot;
            SetWindow(true);
        }

        /// <summary>구매창 닫기 (취소).</summary>
        public void Close()
        {
            _slot = null;
            SetWindow(false);
        }

        /// <summary>index 번째 타워 구매 시도.</summary>
        private void Purchase(int index)
        {
            if (index < 0 || index >= options.Length) return;

            if (debugLog)
            {
                string name = !string.IsNullOrEmpty(options[index].label) ? options[index].label : "(이름없음)";
                Debug.Log($"[TowerPurchase] 버튼 {index + 1} 클릭 — {name} ({options[index].price}G)");
            }

            if (_slot == null)
            {
                if (debugLog) Debug.LogWarning("[TowerPurchase] 대상 슬롯 없음 — 창이 열리지 않은 상태에서 버튼이 눌림.");
                return;
            }

            TowerOption opt = options[index];
            if (opt.towerPrefab == null) return;

            // 돈 차감 시도 — 부족하면 버튼을 빨갛게 깜빡이고 구매 실패(창 유지).
            bool paid = GlobalGameOption.Instance == null || GlobalGameOption.Instance.SpendMoney(opt.price);
            if (!paid)
            {
                if (debugLog) Debug.Log($"[TowerPurchase] 돈 부족 — {opt.price}G 필요.");
                FlashButtonRed(opt.button);
                return;
            }

            // 슬롯 위치에 타워 생성 후 슬롯 삭제.
            Instantiate(opt.towerPrefab, _slot.transform.position, Quaternion.identity);
            Destroy(_slot.gameObject);

            Close();
        }

        /// <summary>돈이 부족할 때 해당 버튼을 잠깐 빨갛게 물들였다 되돌린다.</summary>
        private void FlashButtonRed(Button button)
        {
            if (button == null) return;
            Image img = button.image != null ? button.image : button.GetComponent<Image>();
            if (img == null || _flashing.Contains(img)) return; // 이미 깜빡 중이면 무시(원색 손실 방지).
            StartCoroutine(FlashRoutine(img));
        }

        private IEnumerator FlashRoutine(Image img)
        {
            _flashing.Add(img);
            Color original = img.color;
            img.color = insufficientColor;
            yield return new WaitForSecondsRealtime(flashDuration);
            if (img != null) img.color = original; // 되돌림.
            _flashing.Remove(img);
        }
    }
}
