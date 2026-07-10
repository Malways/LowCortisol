using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game
{
    /// <summary>
    /// 버튼에 연결해 새 게임을 Day 1 부터 시작한다.
    /// 전역 Day 를 1 로, (원하면) 돈을 시작값으로 리셋한 뒤 게임플레이 씬을 로드한다.
    /// 버튼 onClick 에 StartNewGame 을 연결해서 사용.
    /// </summary>
    public class StartGameButton : MonoBehaviour
    {
        [Tooltip("시작할 게임플레이 씬 이름 (Build Settings 에 등록되어 있어야 함).")]
        [SerializeField] private string gameplayScene = "GameplayScene";

        [Tooltip("시작 시 지급할 골드. 음수면 돈을 건드리지 않음. (StartingGoldGrant 에 의존하지 않고 여기서 바로 지급)")]
        [SerializeField] private int startingMoney = 1000;

        /// <summary>버튼 onClick 에 연결 — Day 1 로 새 게임 시작.</summary>
        public void StartNewGame()
        {
            Time.timeScale = 1f; // 이전 연출로 멈춰 있었을 수 있으니 원복

            if (GlobalGameOption.Instance != null)
            {
                GlobalGameOption.Instance.SetDay(1); // 전역 Day 를 1 로 리셋
                if (startingMoney >= 0)
                    GlobalGameOption.Instance.SetMoney(startingMoney); // 시작 골드 직접 지급
            }

            // 지속(DontDestroyOnLoad) 매니저들은 Awake 가 다시 안 도니 새 게임 상태로 명시 리셋.
            // (같은 Day 1 로 재시작해도 확실히 초기화 — 없으면 씬에서 새로 생기니 호출 스킵돼도 무방)
            if (GameOverManager.Instance != null)
                GameOverManager.Instance.ResetForNewGame(); // 혼난 횟수 0 / 게임오버 해제

            StartingGoldGrant grant = FindObjectOfType<StartingGoldGrant>();
            if (grant != null)
                grant.ResetForNewGame(); // 09:01 골드 재지급 허용

            SceneManager.LoadScene(gameplayScene);
        }
    }
}
