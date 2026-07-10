using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// 하루에 일정 인원 이상이 목적지에 도달(=혼남)하면 게임오버.
    /// 방문은 EnemySteering2D 가 RegisterVisit 로 알린다. 하루가 바뀌면 카운터가 리셋된다.
    /// 게임오버 시 지정 이미지를 천천히 페이드아웃한 뒤 GameOver 씬으로 이동한다.
    /// </summary>
    public class GameOverManager : MonoBehaviour
    {
        public static GameOverManager Instance { get; private set; }

        [Header("패배 조건")]
        [Tooltip("하루에 이 인원 이상 방문(혼남)하면 게임오버.")]
        [SerializeField] private int visitLimit = 5;

        [Header("게임오버 전환")]
        [Tooltip("게임오버 시 페이드에 쓸 전체화면 UI 이미지. 비우면 즉시 씬 이동.")]
        [SerializeField] private Image fadeImage;

        [Tooltip("페이드아웃 시간(초). 클수록 천천히.")]
        [SerializeField] private float fadeDuration = 2f;

        [Tooltip("이동할 게임오버 씬 이름 (Build Settings 에 등록되어 있어야 함).")]
        [SerializeField] private string gameOverScene = "GameOver";

        [Tooltip("사장 분노(승리) 시 이동할 엔딩 씬 이름 (Build Settings 등록 필요).")]
        [SerializeField] private string endingScene = "EndingScene";

        [Tooltip("게임오버 연출 중 시간을 멈출지.")]
        [SerializeField] private bool freezeDuringFade = true;

        [Header("피격 피드백")]
        [Tooltip("혼날 때마다 터지는 약한 붉은 화면 플래시의 불투명도. (ScreenFlash 필요)")]
        [Range(0f, 1f)]
        [SerializeField] private float damageFlashAlpha = 0.15f;

        [Tooltip("일일 카운터 리셋에 쓸 시계. 비우면 씬에서 찾음.")]
        [SerializeField] private GameClock clock;

        /// <summary>오늘 혼난(방문당한) 횟수.</summary>
        public int VisitsToday { get; private set; }
        public int VisitLimit => visitLimit;

        /// <summary>혼난 횟수 변경 알림 (현재, 한도). 인디케이터가 구독.</summary>
        public event Action<int, int> OnVisitsChanged;

        private int _lastDay = int.MinValue;
        private bool _gameOver;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            if (clock == null) clock = FindObjectOfType<GameClock>();

            // 페이드 이미지는 평소 투명 + 클릭 통과.
            if (fadeImage != null)
            {
                fadeImage.gameObject.SetActive(true);
                fadeImage.raycastTarget = false;
                SetAlpha(0f);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            // 지속 오브젝트면 이전 씬의 파괴된 시계를 참조할 수 있으니 null 이면 새 씬에서 다시 찾는다.
            if (clock == null) clock = FindObjectOfType<GameClock>();

            // 하루가 바뀌면(다음 날·새 게임·재시작 포함) 게임오버 상태와 혼난 횟수를 리셋.
            // (_gameOver 로 조기 return 하지 않음 — 그래야 오브젝트가 지속되는 세팅에서도 재시작 시 풀림)
            int day = clock != null ? clock.Day : _lastDay;
            if (day != _lastDay)
            {
                _lastDay = day;
                VisitsToday = 0;
                _gameOver = false; // 새 날 = 게임오버 해제
                OnVisitsChanged?.Invoke(VisitsToday, visitLimit);
            }
        }

        /// <summary>새 게임 시작 시 호출 — 게임오버 상태·혼난 횟수를 즉시 리셋. (지속 오브젝트여도 재시작 대응)</summary>
        public void ResetForNewGame()
        {
            _gameOver = false;
            VisitsToday = 0;
            _lastDay = int.MinValue; // 다음 Update 에서 현재 Day 로 재동기화
            OnVisitsChanged?.Invoke(VisitsToday, visitLimit);
        }

        /// <summary>적이 목적지에 도달(방문=혼남). EnemySteering2D 에서 호출한다.</summary>
        public void RegisterVisit()
        {
            if (_gameOver) return;

            VisitsToday++;
            OnVisitsChanged?.Invoke(VisitsToday, visitLimit);

            if (VisitsToday >= visitLimit)
                TriggerGameOver();
            else if (ScreenFlash.Instance != null)
                ScreenFlash.Instance.Flash(1, damageFlashAlpha); // 혼날 때마다 약한 붉은 플래시
        }

        private void TriggerGameOver() => TriggerTransition(gameOverScene);

        /// <summary>사장 분노(승리) — 게임오버와 같은 페이드 연출 후 엔딩 씬으로.</summary>
        public void TriggerEnding() => TriggerTransition(endingScene);

        private void TriggerTransition(string scene)
        {
            if (_gameOver) return;
            _gameOver = true;
            StartCoroutine(TransitionRoutine(scene));
        }

        private IEnumerator TransitionRoutine(string scene)
        {
            if (freezeDuringFade) Time.timeScale = 0f;

            if (fadeImage != null)
            {
                fadeImage.gameObject.SetActive(true);
                fadeImage.raycastTarget = true; // 연출 중 입력 차단
                SetAlpha(1f);                    // 화면을 덮은 뒤

                // 천천히 페이드아웃 (1 → 0). 정지 중에도 unscaled 로 진행.
                float t = 0f;
                while (t < fadeDuration)
                {
                    t += Time.unscaledDeltaTime;
                    SetAlpha(Mathf.Lerp(1f, 0f, fadeDuration > 0f ? t / fadeDuration : 1f));
                    yield return null;
                }
                SetAlpha(0f);
            }

            Time.timeScale = 1f; // 다음 씬을 위해 원복
            SceneManager.LoadScene(scene);
        }

        private void SetAlpha(float a)
        {
            if (fadeImage == null) return;
            Color c = fadeImage.color;
            c.a = a;
            fadeImage.color = c;
        }
    }
}
