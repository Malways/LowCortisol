using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Game
{
    /// <summary>근무 시간 구간.</summary>
    public enum DayPhase { Morning, Lunch, Afternoon, Done }

    /// <summary>
    /// 게임 내 시계. 9시에 시작해 0.5초당 1분씩 흘러 18시에 종료된다.
    /// 09~12 아침(1차 웨이브), 12~13 점심(휴식), 13~18 오후(2차 웨이브).
    /// 구간이 바뀌면 onPhaseChanged, 종료 시 onDayEnded 를 호출해 웨이브 등과 연결할 수 있다.
    /// </summary>
    public class GameClock : MonoBehaviour
    {
        [System.Serializable] public class PhaseEvent : UnityEvent<DayPhase> { }

        [Header("시간")]
        [Tooltip("시작 시각(시).")]
        [SerializeField] private float startHour = 9f;

        [Tooltip("종료 시각(시).")]
        [SerializeField] private float endHour = 18f;

        [Tooltip("게임 1분에 해당하는 실제 시간(초). 0.5 = 0.5초당 1분.")]
        [SerializeField] private float realSecondsPerGameMinute = 0.5f;

        [Tooltip("씬 시작 시 자동으로 시계 시작.")]
        [SerializeField] private bool autoStart = true;

        [Tooltip("시작 Day 번호.")]
        [SerializeField] private int startDay = 1;

        [Header("구간 경계 (시)")]
        [Tooltip("점심 시작 시각.")]
        [SerializeField] private float lunchStartHour = 12f;

        [Tooltip("오후 시작 시각.")]
        [SerializeField] private float afternoonStartHour = 13f;

        [Header("UI")]
        [Tooltip("시각 표시 (예: 09:00).")]
        [SerializeField] private TMP_Text timeLabel;

        [Tooltip("구간 이름 표시 (예: 아침).")]
        [SerializeField] private TMP_Text phaseLabel;

        [Tooltip("Day 표시 (예: Day 1).")]
        [SerializeField] private TMP_Text dayLabel;

        [Header("이벤트")]
        [Tooltip("구간이 바뀔 때 호출. (DayPhase 인자 — 코드 구독용)")]
        public PhaseEvent onPhaseChanged;

        [Header("구간별 이벤트 (인스펙터 연결용, 인자 없음)")]
        [Tooltip("아침(09시) 시작 시. 1차 웨이브 시작 등.")]
        public UnityEvent onMorning;

        [Tooltip("점심(12시) 시작 시. 전체 휴식 등.")]
        public UnityEvent onLunch;

        [Tooltip("오후(13시) 시작 시. 2차 웨이브 시작 등.")]
        public UnityEvent onAfternoon;

        [Tooltip("18시 도달로 하루가 끝날 때 호출.")]
        public UnityEvent onDayEnded;

        private float _minutes;     // 자정 기준 경과 분 (09:00 = 540)
        private int _day;
        private bool _running;
        private DayPhase _phase = DayPhase.Morning;

        public int Day => _day;
        public int Hour => Mathf.FloorToInt(_minutes / 60f);
        public int Minute => Mathf.FloorToInt(_minutes % 60f);

        /// <summary>자정 기준 현재 분. 스케줄 비교에 사용.</summary>
        public int MinutesOfDay => Mathf.FloorToInt(_minutes);

        public DayPhase Phase => _phase;

        /// <summary>0(시작 시각) ~ 1(종료 시각) 진행도. 배경색 등에 사용.</summary>
        public float DayProgress => Mathf.InverseLerp(startHour * 60f, endHour * 60f, _minutes);

        /// <summary>AM/PM 12시간제 표기. 예: "AM 09:00", "PM 01:30".</summary>
        public string TimeText
        {
            get
            {
                int h12 = Hour % 12;
                if (h12 == 0) h12 = 12;
                string ampm = Hour < 12 ? "AM" : "PM";
                return $"{ampm} {h12:00}:{Minute:00}";
            }
        }

        private void Start()
        {
            // 전역 Day 가 있으면 그 값으로 시작(씬 재사용/인터미션 복귀 대응), 없으면 startDay.
            _day = GlobalGameOption.Instance != null ? GlobalGameOption.Instance.Day : startDay;
            _minutes = startHour * 60f;
            _phase = PhaseAt(_minutes);
            UpdateUI();

            FirePhaseEvents(_phase); // 시작 구간(아침)도 알림 → 1차 웨이브 시작 훅
            if (autoStart) _running = true;
        }

        public void StartClock() => _running = true;
        public void StopClock() => _running = false;

        private void Update()
        {
            if (!_running) return;

            // 실제 dt 초 → 게임 분. (0.5초당 1분이면 실제 1초 = 게임 2분)
            _minutes += Time.deltaTime / Mathf.Max(0.0001f, realSecondsPerGameMinute);

            // 하루 종료(18시) 처리.
            if (_minutes >= endHour * 60f)
            {
                EndDay();
                return;
            }

            // 구간 전환 감지.
            DayPhase newPhase = PhaseAt(_minutes);
            if (newPhase != _phase)
            {
                _phase = newPhase;
                FirePhaseEvents(_phase);
            }

            UpdateUI();
        }

        /// <summary>18시 도달 — 하루 종료 알림 후 시계 정지. (리셋하지 않음)</summary>
        private void EndDay()
        {
            _minutes = endHour * 60f;
            _phase = DayPhase.Done;
            _running = false;        // 18시에 멈춤 — 다음 날로 리셋하지 않는다
            FirePhaseEvents(_phase); // onPhaseChanged(Done) + onDayEnded
            UpdateUI();
        }

        /// <summary>다음 날 시작 — 외부(상점/인터미션 등)에서 호출해 09시부터 재개.</summary>
        public void StartNextDay()
        {
            // 전역 Day 를 권위로 삼아 증가시키고 시계도 맞춘다.
            if (GlobalGameOption.Instance != null)
            {
                GlobalGameOption.Instance.AdvanceDay();
                _day = GlobalGameOption.Instance.Day;
            }
            else _day++;

            _minutes = startHour * 60f;
            _phase = DayPhase.Morning;
            FirePhaseEvents(_phase); // onPhaseChanged(Morning) + onMorning
            UpdateUI();
            _running = true;
        }

        /// <summary>점심(휴식) 중인지.</summary>
        public static bool IsLunchBreak { get; private set; }

        /// <summary>업무 종료(퇴근) 이후인지.</summary>
        public static bool IsWorkOver { get; private set; }

        /// <summary>타워 공격을 멈춰야 하는지 (점심 또는 퇴근 후).</summary>
        public static bool AttacksPaused => IsLunchBreak || IsWorkOver;

        /// <summary>구간 전환 알림 — 일반 이벤트 + 구간별 전용 이벤트.</summary>
        private void FirePhaseEvents(DayPhase phase)
        {
            IsLunchBreak = phase == DayPhase.Lunch;
            IsWorkOver = phase == DayPhase.Done;
            onPhaseChanged?.Invoke(phase);
            switch (phase)
            {
                case DayPhase.Morning:
                    onMorning?.Invoke();
                    break;
                case DayPhase.Lunch:
                    onLunch?.Invoke();
                    break;
                case DayPhase.Afternoon:
                    onAfternoon?.Invoke();
                    ToastMessage.Instance?.Show("점심 시간 종료!", "이제 오후만 버티면...");
                    break;
                case DayPhase.Done:
                    onDayEnded?.Invoke();
                    ToastMessage.Instance?.Show("저녁 업무 종료!", "저는 먼저 들어가보겠습니다!");
                    break;
            }
        }

        private DayPhase PhaseAt(float minutes)
        {
            if (minutes >= endHour * 60f) return DayPhase.Done;
            if (minutes >= afternoonStartHour * 60f) return DayPhase.Afternoon;
            if (minutes >= lunchStartHour * 60f) return DayPhase.Lunch;
            return DayPhase.Morning;
        }

        private void UpdateUI()
        {
            if (timeLabel != null) timeLabel.text = $"Day {_day}  {TimeText}";
            if (phaseLabel != null) phaseLabel.text = PhaseName(_phase);
            if (dayLabel != null) dayLabel.text = $"Day {_day}";
        }

        private static string PhaseName(DayPhase p)
        {
            switch (p)
            {
                case DayPhase.Morning: return "아침";
                case DayPhase.Lunch: return "점심";
                case DayPhase.Afternoon: return "오후";
                default: return "퇴근";
            }
        }
    }
}
