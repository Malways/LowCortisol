using UnityEngine;

namespace Game
{
    /// <summary>
    /// 지정한 Day의 지정 시각(기본 09:01)이 되면 시작 골드를 지급(설정)한다.
    /// 인스펙터 이벤트 연결에 의존하지 않고 시계를 직접 감시한다 — onMorning 연결 없이도 동작.
    /// 씬을 재로드하지 않고 재사용해도, targetDay 에 다시 들어오면 시작 금액으로 리셋되어 새 게임을 깔끔히 시작한다.
    /// </summary>
    public class StartingGoldGrant : MonoBehaviour
    {
        [Tooltip("이 Day에 지급.")]
        [SerializeField] private int targetDay = 1;

        [Tooltip("지급(설정)할 시작 골드.")]
        [SerializeField] private int startingGold = 1000;

        [Tooltip("지급 시각 — 시.")]
        [SerializeField] private int grantHour = 9;

        [Tooltip("지급 시각 — 분. (기본 1분: 09:01)")]
        [SerializeField] private int grantMinute = 1;

        [Tooltip("시각을 읽어올 시계. 비우면 씬에서 찾는다.")]
        [SerializeField] private GameClock clock;

        private bool _granted; // targetDay 에서 한 번만 지급

        private void Awake()
        {
            if (clock == null) clock = FindObjectOfType<GameClock>();
        }

        private void Update()
        {
            // 지속 오브젝트면 이전 씬의 파괴된 시계를 참조할 수 있으니 null 이면 새 씬에서 다시 찾는다.
            if (clock == null) clock = FindObjectOfType<GameClock>();
            if (clock == null) return;

            // 대상 Day가 아니면 대기 상태로 리셋 (다음에 targetDay 로 돌아오면 다시 지급).
            if (clock.Day != targetDay) { _granted = false; return; }
            if (_granted) return;

            // 지정 시각(예: 09:01)에 도달하면 지급.
            if (clock.MinutesOfDay < grantHour * 60 + grantMinute) return;

            Grant();
        }

        private void Grant()
        {
            if (GlobalGameOption.Instance == null) return;
            GlobalGameOption.Instance.SetMoney(startingGold);
            _granted = true;
        }

        /// <summary>새 게임 시작 시 호출 — 지급 플래그를 풀어 같은 Day 1 이어도 다시 지급되게 한다. (지속 오브젝트 대응)</summary>
        public void ResetForNewGame() => _granted = false;
    }
}
