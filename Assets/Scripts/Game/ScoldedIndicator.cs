using TMPro;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 오늘 "혼난 횟수"(적이 목적지에 도달한 수)를 표시한다. GameOverManager 의 OnVisitsChanged 를 구독.
    /// 예: "현재 혼난 횟수 : 2 / 5"
    /// </summary>
    public class ScoldedIndicator : MonoBehaviour
    {
        [Tooltip("표시할 텍스트.")]
        [SerializeField] private TMP_Text label;

        [Tooltip("앞에 붙일 문구.")]
        [SerializeField] private string prefix = "현재 혼난 횟수 : ";

        [Tooltip("한도(/5)까지 함께 표시할지.")]
        [SerializeField] private bool showLimit = true;

        private GameOverManager _mgr;

        private void Reset() => label = GetComponent<TMP_Text>();

        private void OnEnable() => TrySubscribe();

        private void OnDisable()
        {
            if (_mgr != null) _mgr.OnVisitsChanged -= Render;
            _mgr = null;
        }

        private void Update()
        {
            // 매니저가 늦게 생기는 경우 대비해 구독될 때까지 시도.
            if (_mgr == null) TrySubscribe();
        }

        private void TrySubscribe()
        {
            if (GameOverManager.Instance == null) return;

            _mgr = GameOverManager.Instance;
            _mgr.OnVisitsChanged += Render;
            Render(_mgr.VisitsToday, _mgr.VisitLimit); // 초기값 즉시 표시
        }

        private void Render(int current, int limit)
        {
            if (label == null) return;
            label.text = showLimit ? $"{prefix}{current} / {limit}" : $"{prefix}{current}";
        }
    }
}
