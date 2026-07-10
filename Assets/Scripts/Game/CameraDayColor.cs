using UnityEngine;

namespace Game
{
    /// <summary>
    /// 메인 카메라에 부착. GameClock 진행도에 따라 카메라 배경색을 낮 → 해질녘으로 보간한다.
    /// Camera 의 Clear Flags 를 Solid Color 로 두어야 배경색이 보인다.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraDayColor : MonoBehaviour
    {
        [Tooltip("시간을 읽어올 시계. 비우면 씬에서 찾는다.")]
        [SerializeField] private GameClock clock;

        [Tooltip("하루 진행도(0=시작/낮 ~ 1=종료/해질녘)에 따른 배경색.")]
        [SerializeField] private Gradient dayGradient;

        private Camera _cam;

        private void Reset()
        {
            // 기본 그라디언트: 파란 낮 → 노을 → 저무는 보랏빛.
            dayGradient = new Gradient
            {
                colorKeys = new[]
                {
                    new GradientColorKey(new Color(0.53f, 0.81f, 0.92f), 0.0f), // 낮 하늘색
                    new GradientColorKey(new Color(1.00f, 0.62f, 0.30f), 0.8f), // 노을 주황
                    new GradientColorKey(new Color(0.28f, 0.20f, 0.36f), 1.0f)  // 해질녘 보라
                },
                alphaKeys = new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                }
            };
        }

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (clock == null) clock = FindObjectOfType<GameClock>();
        }

        private void Update()
        {
            if (clock == null || dayGradient == null) return;
            _cam.backgroundColor = dayGradient.Evaluate(clock.DayProgress);
        }
    }
}
