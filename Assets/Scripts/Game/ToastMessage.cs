using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// 잠깐 나타났다 사라지는 토스트 메시지(제목 + 내용). 페이드 인 → 유지 → 페이드 아웃.
    /// 씬에 하나만 두고 ToastMessage.Instance.Show(제목, 내용) 으로 띄운다.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ToastMessage : MonoBehaviour
    {
        public static ToastMessage Instance { get; private set; }

        [Header("참조")]
        [Tooltip("배경 이미지 (제목·내용 뒤). CanvasGroup 으로 함께 페이드된다.")]
        [SerializeField] private Image background;

        [Tooltip("제목 텍스트.")]
        [SerializeField] private TMP_Text titleLabel;

        [Tooltip("내용 텍스트.")]
        [SerializeField] private TMP_Text contentLabel;

        [Tooltip("배경 색.")]
        [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.8f);

        [Header("타이밍")]
        [SerializeField] private float fadeInDuration = 0.25f;
        [SerializeField] private float holdDuration = 2f;
        [SerializeField] private float fadeOutDuration = 0.5f;

        private CanvasGroup _group;
        private Coroutine _routine;
        private float _hold;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;

            if (background != null) background.color = backgroundColor;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>토스트를 띄운다. holdOverride 가 0 이상이면 그 시간만큼 유지(짧게 등).</summary>
        public void Show(string title, string content, float holdOverride = -1f)
        {
            if (titleLabel != null) titleLabel.text = title;
            if (contentLabel != null) contentLabel.text = content;

            _hold = holdOverride >= 0f ? holdOverride : holdDuration;

            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(ShowRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            yield return Fade(_group.alpha, 1f, fadeInDuration);
            yield return new WaitForSeconds(_hold);
            yield return Fade(1f, 0f, fadeOutDuration);
            _routine = null;
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                _group.alpha = Mathf.Lerp(from, to, duration > 0f ? t / duration : 1f);
                yield return null;
            }
            _group.alpha = to;
        }
    }
}
