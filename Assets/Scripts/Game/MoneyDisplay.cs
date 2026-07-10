using TMPro;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// GlobalGameOption 의 돈을 TMP 로 표시한다. 값이 바뀌면 숫자가 카운트업되고,
    /// 색이 잠깐 바뀌며 살짝 커졌다 돌아오는 애니메이션을 재생한다.
    /// </summary>
    public class MoneyDisplay : MonoBehaviour
    {
        [Header("참조")]
        [Tooltip("돈을 표시할 텍스트.")]
        [SerializeField] private TMP_Text label;

        [Header("표기")]
        [SerializeField] private string prefix = "";
        [SerializeField] private string suffix = "G";

        [Header("애니메이션")]
        [Tooltip("바뀐 값까지 숫자가 올라가는 시간(초).")]
        [SerializeField] private float countDuration = 0.3f;

        [Tooltip("변화 시 강조 시간(색·크기)(초).")]
        [SerializeField] private float flashDuration = 0.3f;

        [Tooltip("강조 시 최대 배율.")]
        [SerializeField] private float punchScale = 1.125f;

        [Tooltip("증가 시 색.")]
        [SerializeField] private Color increaseColor = new Color(0.3f, 1f, 0.4f);

        [Tooltip("감소 시 색.")]
        [SerializeField] private Color decreaseColor = new Color(1f, 0.4f, 0.4f);

        private GlobalGameOption _option;

        private int _target;
        private float _displayed;
        private bool _initialized;

        // 카운트업 진행.
        private float _countFrom;
        private float _countTimer;

        // 강조(색·크기).
        private float _flashTimer;
        private Color _flashColor;
        private bool _flashPunch; // true면 크기 펀치까지(획득), false면 색만(소비).

        private Color _baseColor = Color.white;
        private Vector3 _baseScale = Vector3.one;

        private void Reset()
        {
            label = GetComponent<TMP_Text>();
        }

        private void Awake()
        {
            if (label != null) _baseColor = label.color;
            _baseScale = transform.localScale;
        }

        private void OnEnable() => TrySubscribe();

        private void OnDisable()
        {
            if (_option != null)
                _option.OnMoneyChanged -= OnMoneyChanged;
            _option = null;
        }

        private void TrySubscribe()
        {
            if (GlobalGameOption.Instance == null) return;

            _option = GlobalGameOption.Instance;
            _option.OnMoneyChanged += OnMoneyChanged;

            // 초기값은 애니메이션 없이 즉시 표시.
            _target = _option.Money;
            _displayed = _target;
            _initialized = true;
            Render();
        }

        private void OnMoneyChanged(int money)
        {
            int delta = money - _target;
            _target = money;

            if (!_initialized)
            {
                _displayed = money;
                _initialized = true;
                Render();
                return;
            }

            if (delta == 0) return;

            // 카운트업 시작.
            _countFrom = _displayed;
            _countTimer = 0f;

            // 강조 시작. 획득은 색+크기, 소비는 색만.
            _flashTimer = flashDuration;
            _flashColor = delta > 0 ? increaseColor : decreaseColor;
            _flashPunch = delta > 0;
        }

        private void Update()
        {
            if (_option == null) { TrySubscribe(); return; }

            // 숫자 카운트업.
            if (!Mathf.Approximately(_displayed, _target))
            {
                _countTimer += Time.deltaTime;
                float k = countDuration > 0f ? Mathf.Clamp01(_countTimer / countDuration) : 1f;
                _displayed = Mathf.Lerp(_countFrom, _target, k);
            }

            // 색·크기 강조.
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                float f = Mathf.Clamp01(_flashTimer / flashDuration); // 1 → 0
                if (label != null) label.color = Color.Lerp(_baseColor, _flashColor, f);
                // 획득 시에만 크기 펀치, 소비 시엔 색만.
                transform.localScale = _flashPunch
                    ? Vector3.Lerp(_baseScale, _baseScale * punchScale, f)
                    : _baseScale;
            }
            else
            {
                if (label != null) label.color = _baseColor;
                transform.localScale = _baseScale;
            }

            Render();
        }

        private void Render()
        {
            if (label != null)
                label.text = $"{prefix}{Mathf.RoundToInt(_displayed):N0}{suffix}";
        }
    }
}
