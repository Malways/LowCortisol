using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// 화면 전체를 덮는 Image 를 지정 색으로 N번 깜빡인다. (화재경보 등)
    /// 씬에 하나 두고 ScreenFlash.Instance.Flash(횟수) 로 호출.
    /// </summary>
    public class ScreenFlash : MonoBehaviour
    {
        public static ScreenFlash Instance { get; private set; }

        [Tooltip("화면 전체를 덮는 UI Image (풀스크린 Stretch).")]
        [SerializeField] private Image overlay;

        [SerializeField] private Color color = new Color(1f, 0f, 0f, 1f);

        [Tooltip("한 번 깜빡일 때 최대 불투명도.")]
        [Range(0f, 1f)]
        [SerializeField] private float maxAlpha = 0.35f;

        [Tooltip("한 번 깜빡이는 데 걸리는 시간(초).")]
        [SerializeField] private float pulseDuration = 0.45f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SetAlpha(0f);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>기본 불투명도로 지정 횟수만큼 깜빡인다.</summary>
        public void Flash(int pulses) => Flash(pulses, maxAlpha);

        /// <summary>불투명도를 지정해 깜빡인다. (예: 피격 시 약한 붉은 플래시)</summary>
        public void Flash(int pulses, float pulseAlpha)
        {
            if (overlay == null) return;
            StopAllCoroutines();
            StartCoroutine(FlashRoutine(pulses, Mathf.Clamp01(pulseAlpha)));
        }

        private IEnumerator FlashRoutine(int pulses, float alpha)
        {
            for (int i = 0; i < pulses; i++)
                yield return Pulse(alpha);
            SetAlpha(0f);
        }

        private IEnumerator Pulse(float alpha)
        {
            float half = pulseDuration * 0.5f;

            // 올렸다가
            float t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                SetAlpha(Mathf.Lerp(0f, alpha, t / half));
                yield return null;
            }
            // 내림
            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                SetAlpha(Mathf.Lerp(alpha, 0f, t / half));
                yield return null;
            }
        }

        private void SetAlpha(float a)
        {
            Color c = color;
            c.a = a;
            overlay.color = c;
        }
    }
}
