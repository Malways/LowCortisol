using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game
{
    /// <summary>
    /// 저녁 업무 종료(GameClock.onDayEnded) 후 일정 시간이 지나면 인터미션 씬을 가산(Additive) 로드하고,
    /// 다시 일정 시간 뒤 자동으로 언로드하며 다음 날을 시작한다.
    /// 게임플레이 씬은 언로드되지 않으므로 타워·배치 등 상태가 그대로 유지된다.
    /// 다음 날 진행은 GameClock.StartNextDay() → GlobalGameOption.Day 가 증가하는 방식.
    /// </summary>
    public class DayTransitionManager : MonoBehaviour
    {
        [Tooltip("시계. 비우면 씬에서 찾음.")]
        [SerializeField] private GameClock clock;

        [Tooltip("업무 종료 후 인터미션으로 넘어가기까지 대기(초).")]
        [SerializeField] private float delayBeforeIntermission = 5f;

        [Tooltip("인터미션 씬을 보여줄 시간(초). 이후 자동 복귀.")]
        [SerializeField] private float intermissionDuration = 3f;

        [Tooltip("가산 로드할 인터미션 씬 이름 (Build Settings 등록 필요).")]
        [SerializeField] private string intermissionScene = "Intermission";

        [Tooltip("인터미션 중 게임 시간을 멈출지.")]
        [SerializeField] private bool freezeDuringIntermission = true;

        [Tooltip("인터미션 동안 잠깐 끌 원래 씬의 캔버스(들). 복귀 시 다시 켜짐.")]
        [SerializeField] private GameObject[] sceneCanvases;

        private bool _running;

        private void Awake()
        {
            if (clock == null) clock = FindObjectOfType<GameClock>();
        }

        private void OnEnable()
        {
            if (clock != null) clock.onDayEnded.AddListener(OnDayEnded);
        }

        private void OnDisable()
        {
            if (clock != null) clock.onDayEnded.RemoveListener(OnDayEnded);
        }

        private void OnDayEnded()
        {
            if (_running) return; // 중복 방지
            _running = true;
            StartCoroutine(TransitionRoutine());
        }

        private IEnumerator TransitionRoutine()
        {
            // 1) 업무 종료 후 대기. (게임 정지와 무관하게 실시간)
            yield return new WaitForSecondsRealtime(delayBeforeIntermission);

            // 1-b) 인터미션 로드 직전, 남아있는 적 전부 제거 (Day 2 를 깨끗하게 시작).
            ClearAllEnemies();

            // 1-c) 원래 씬 캔버스 잠깐 끄기 (인터미션이 게임 UI 위에 깔끔히 보이게).
            SetSceneCanvases(false);

            // 2) 인터미션 가산 로드 + 게임 정지. (게임플레이 씬은 그대로 살아 있음)
            if (freezeDuringIntermission) Time.timeScale = 0f;
            yield return SceneManager.LoadSceneAsync(intermissionScene, LoadSceneMode.Additive);

            // 3) N초 뒤 자동 복귀.
            yield return new WaitForSecondsRealtime(intermissionDuration);

            // 4) 인터미션 언로드 + 정지 해제 + 원래 씬 캔버스 다시 켜기.
            yield return SceneManager.UnloadSceneAsync(intermissionScene);
            SetSceneCanvases(true);
            Time.timeScale = 1f;

            // 5) 다음 날 시작 (GlobalGameOption.Day 도 함께 증가).
            if (clock != null) clock.StartNextDay();

            _running = false;
        }

        /// <summary>원래 씬의 지정 캔버스들을 켜고 끈다.</summary>
        private void SetSceneCanvases(bool on)
        {
            if (sceneCanvases == null) return;
            foreach (GameObject canvas in sceneCanvases)
                if (canvas != null) canvas.SetActive(on);
        }

        /// <summary>씬에 남아있는 모든 적을 제거한다.</summary>
        private static void ClearAllEnemies()
        {
            EnemySteering2D[] enemies = FindObjectsByType<EnemySteering2D>(FindObjectsSortMode.None);
            foreach (EnemySteering2D enemy in enemies)
                if (enemy != null) Destroy(enemy.gameObject);
        }
    }
}
