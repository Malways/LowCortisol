using UnityEngine;

namespace Game
{
    /// <summary>
    /// 점심 시간이 되면 맵의 모든 적을 '휴식', 업무 종료면 '퇴근' 상태로 만든다. (onPhaseChanged 연결)
    /// 알람 사운드는 인스펙터 배선과 무관하게, 코드로 GameClock 의 점심 시작/종료·퇴근 이벤트를 직접 구독해 울린다.
    /// </summary>
    public class LunchBreak : MonoBehaviour
    {
        [Tooltip("점심 시작·종료·퇴근 시 한 번 재생할 알람 사운드.")]
        [SerializeField] private AudioClip lunchSound;

        [Tooltip("알람 이벤트를 구독할 시계. 비우면 씬에서 찾음.")]
        [SerializeField] private GameClock clock;

        private void Awake()
        {
            if (clock == null) clock = FindObjectOfType<GameClock>();
        }

        private void OnEnable()
        {
            if (clock == null) return;
            // 점심 시작·종료·퇴근 세 시점에 알람. (인스펙터 배선 없이도 확실히 동작)
            clock.onLunch.AddListener(PlayLunchAlarm);
            clock.onAfternoon.AddListener(PlayLunchAlarm);
            clock.onDayEnded.AddListener(PlayLunchAlarm);
        }

        private void OnDisable()
        {
            if (clock == null) return;
            clock.onLunch.RemoveListener(PlayLunchAlarm);
            clock.onAfternoon.RemoveListener(PlayLunchAlarm);
            clock.onDayEnded.RemoveListener(PlayLunchAlarm);
        }

        /// <summary>GameClock.onPhaseChanged 에 연결. 점심이면 휴식, 업무 종료면 퇴근.</summary>
        public void OnPhaseChanged(DayPhase phase)
        {
            if (phase == DayPhase.Lunch) ApplyRestToAll();
            else if (phase == DayPhase.Done) ApplyLeaveWorkToAll();
        }

        /// <summary>점심 알람을 한 번 재생. (점심 시작/종료·퇴근 공통, 이벤트 구독으로 호출)</summary>
        private void PlayLunchAlarm()
        {
            if (lunchSound != null && SfxManager.Instance != null)
                SfxManager.Instance.PlayOneShot(lunchSound);
        }

        /// <summary>맵에 존재하는 모든 적을 휴식 상태로. (점심 진입 시 1회성 이벤트라 FindObjects 로 충분)</summary>
        public void ApplyRestToAll()
        {
            EnemySteering2D[] enemies = FindObjectsByType<EnemySteering2D>(FindObjectsSortMode.None);
            foreach (EnemySteering2D enemy in enemies)
                enemy.Rest();

            if (ToastMessage.Instance != null)
                ToastMessage.Instance.Show("점심시간!", "모든 직원이 걸음을 멈추고 돌아갑니다. \n보수는 받을 수 없습니다.");
        }

        /// <summary>업무 종료 — 모든 적을 퇴근(휴식이되 다른 대사) 상태로.</summary>
        public void ApplyLeaveWorkToAll()
        {
            EnemySteering2D[] enemies = FindObjectsByType<EnemySteering2D>(FindObjectsSortMode.None);
            foreach (EnemySteering2D enemy in enemies)
                enemy.LeaveWork();
        }
    }
}
