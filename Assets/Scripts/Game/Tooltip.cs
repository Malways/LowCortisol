using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// 마우스 아래의 적을 감지해 커서 옆에 이름 툴팁을 띄운다.
    /// 적 밑에 붙는 라벨 대신, 호버할 때만 마우스를 따라다니는 UI 툴팁으로 표시한다.
    /// Screen Space - Overlay 캔버스 아래에 두고 사용한다.
    /// </summary>
    public class Tooltip : MonoBehaviour
    {
        public static Tooltip Instance { get; private set; }

        [Tooltip("월드 좌표 변환에 쓸 카메라. 비우면 Camera.main.")]
        [SerializeField] private Camera worldCamera;

        [Tooltip("보이고 숨기고 이동시킬 툴팁 패널(배경+텍스트의 부모).")]
        [SerializeField] private RectTransform tooltipRoot;

        [Tooltip("툴팁에 표시할 텍스트.")]
        [SerializeField] private TMP_Text tooltipText;

        [Tooltip("툴팁을 띄울 대상 레이어 (예: Enemy, Tower).")]
        [SerializeField] private LayerMask hoverMask;

        [Tooltip("커서로부터의 픽셀 오프셋.")]
        [SerializeField] private Vector2 cursorOffset = new Vector2(18f, -18f);

        [Tooltip("텍스트 주변 배경 여백(좌우, 상하).")]
        [SerializeField] private Vector2 padding = new Vector2(12f, 8f);

        [Header("돈 부족 플래시 (배경만 살짝)")]
        [Tooltip("붉게 물들일 배경 이미지 (선택). 비우면 tooltipRoot 에서 자동 탐색.")]
        [SerializeField] private Image background;

        [Tooltip("붉은 기운의 목표 색.")]
        [SerializeField] private Color flashColor = Color.red;

        [Tooltip("얼마나 붉어질지 (0=변화 없음, 1=완전히 flashColor). 살짝만.")]
        [Range(0f, 1f)]
        [SerializeField] private float flashStrength = 0.35f;

        [Tooltip("붉었다 원색으로 돌아오는 시간(초).")]
        [SerializeField] private float flashDuration = 0.35f;

        private Color _bgBaseColor = Color.white;
        private Coroutine _flashRoutine;

        private void Reset()
        {
            worldCamera = Camera.main;
        }

        private void Awake()
        {
            Instance = this;

            if (worldCamera == null) worldCamera = Camera.main;
            if (tooltipRoot != null)
            {
                // 피벗을 좌상단으로 → 패널이 커서 기준 오른쪽·아래로 펼쳐져 우하단에 표시된다.
                tooltipRoot.pivot = new Vector2(0f, 1f);
                tooltipRoot.gameObject.SetActive(false);
            }

            // 플래시용 배경 원래 색 캡처. (글씨는 건드리지 않음)
            if (background == null && tooltipRoot != null) background = tooltipRoot.GetComponent<Image>();
            if (background != null) _bgBaseColor = background.color;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>툴팁을 잠깐 빨갛게 물들였다 원래 색으로 되돌린다. (예: 돈 부족 시)</summary>
        public void FlashRed()
        {
            if (!isActiveAndEnabled) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            if (background == null) { _flashRoutine = null; yield break; }

            // 배경만 살짝(flashStrength) 붉었다가 서서히 원색으로.
            float t = flashDuration;
            while (t > 0f)
            {
                t -= Time.unscaledDeltaTime;
                float k = flashDuration > 0f ? Mathf.Clamp01(t / flashDuration) : 0f; // 1→0
                background.color = Color.Lerp(_bgBaseColor, flashColor, k * flashStrength);
                yield return null;
            }
            background.color = _bgBaseColor;
            _flashRoutine = null;
        }

        private void Update()
        {
            Camera cam = worldCamera != null ? worldCamera : Camera.main;
            if (cam == null || tooltipRoot == null || tooltipText == null)
                return;

            // 마우스 위치를 월드 좌표로 바꿔 그 지점의 콜라이더를 찾는다.
            Vector2 worldPoint = cam.ScreenToWorldPoint(Input.mousePosition);
            Collider2D hit = Physics2D.OverlapPoint(worldPoint, hoverMask);
            ITooltipTarget target = hit != null ? hit.GetComponentInParent<ITooltipTarget>() : null;

            // 십자 대상을 먼저 콕 집어 찾고(그러면 다른 컴포넌트가 뭐든 정확), 없으면 일반 사거리(원).
            if (RangeIndicator2D.Instance != null)
            {
                ICrossRange cross = hit != null ? hit.GetComponentInParent<ICrossRange>() : null;
                if (cross != null)
                {
                    RangeIndicator2D.Instance.ShowCross(cross.Center, cross.Range); // 십자
                }
                else
                {
                    ITowerRange towerRange = hit != null ? hit.GetComponentInParent<ITowerRange>() : null;
                    if (towerRange != null)
                        RangeIndicator2D.Instance.ShowAt(towerRange.Center, towerRange.Range); // 원
                    else
                        RangeIndicator2D.Instance.Hide();
                }
            }

            if (target != null)
            {
                string info = target.GetTooltipText();
                tooltipText.text = info;
                if (!tooltipRoot.gameObject.activeSelf)
                    tooltipRoot.gameObject.SetActive(true);
                ResizeToText(info);
                FollowMouse();
            }
            else if (tooltipRoot.gameObject.activeSelf)
            {
                tooltipRoot.gameObject.SetActive(false);
            }
        }

        /// <summary>배경 크기를 텍스트에 맞춰 늘리거나 줄인다. (여백 포함)</summary>
        private void ResizeToText(string text)
        {
            // 텍스트가 필요로 하는 크기 + 여백만큼 배경 사이즈를 잡는다.
            Vector2 textSize = tooltipText.GetPreferredValues(text);
            tooltipRoot.sizeDelta = textSize + padding * 2f;
        }

        /// <summary>툴팁을 마우스 옆에 두되, 화면 밖으로 나가지 않게 보정한다.</summary>
        private void FollowMouse()
        {
            Vector2 pos = (Vector2)Input.mousePosition + cursorOffset;

            // 툴팁 크기만큼 화면 안쪽으로 클램프 (Overlay 캔버스, 스케일 1 기준).
            Vector2 size = tooltipRoot.rect.size;
            pos.x = Mathf.Clamp(pos.x, 0f, Screen.width - size.x);
            pos.y = Mathf.Clamp(pos.y, size.y, Screen.height);

            tooltipRoot.position = pos;
        }
    }
}
