using TMPro;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 인터미션 씬에서 Day 에 맞는 텍스트를 표시한다.
    /// GlobalGameOption.Day 를 읽어(없으면 fallbackDay) dayOffset 을 더한 날짜의 문구를 보여준다.
    /// 인터미션은 다음 날로 넘어가는 전환이라, 로드 시점의 Day 는 아직 "방금 끝난 날" → 기본 offset +1 이면 "다가올 날"을 표시.
    /// 날짜별 커스텀 문구가 있으면 그걸, 없으면 형식 문자열({0}=Day)로 표시.
    /// </summary>
    public class IntermissionDayText : MonoBehaviour
    {
        [System.Serializable]
        public class DayMessage
        {
            [Tooltip("이 Day 에 표시할 문구.")]
            public int day = 1;

            [TextArea]
            public string message;
        }

        [Tooltip("표시할 텍스트. 비우면 자기 컴포넌트.")]
        [SerializeField] private TMP_Text label;

        [Tooltip("표시 기준 Day 보정. 인터미션은 다음 날 전환이라 기본 +1(다가올 날). 방금 끝난 날을 쓰려면 0.")]
        [SerializeField] private int dayOffset = 1;

        [Header("클리어 표시 (선택)")]
        [Tooltip("\"Day N Cleared!\" 를 표시할 별도 TMP 텍스트. 비우면 표시 안 함.")]
        [SerializeField] private TMP_Text clearedLabel;

        [Tooltip("클리어 표시에 쓸 Day 보정. 방금 끝난(클리어한) 날이라 기본 0.")]
        [SerializeField] private int clearedDayOffset = 0;

        [Tooltip("클리어 문구 형식. {0} = Day 숫자.")]
        [SerializeField] private string clearedFormat = "Day {0} Cleared!";

        [Tooltip("전역 Day 를 못 읽을 때 사용할 기본 Day (인터미션 씬 단독 테스트용).")]
        [SerializeField] private int fallbackDay = 1;

        [Tooltip("날짜별 커스텀 문구. 해당 Day 가 있으면 우선 사용.")]
        [SerializeField] private DayMessage[] messages;

        [Tooltip("커스텀 문구가 없을 때의 형식. {0} = Day 숫자.")]
        [SerializeField] private string fallbackFormat = "Day {0}";

        private void Reset() => label = GetComponent<TMP_Text>();

        private void OnEnable() => Refresh();

        /// <summary>현재 Day 에 맞춰 텍스트를 다시 계산해 표시.</summary>
        public void Refresh()
        {
            int baseDay = GlobalGameOption.Instance != null ? GlobalGameOption.Instance.Day : fallbackDay;

            // 메인 라벨: 다가올 날(기본 +1)의 문구.
            if (label != null)
            {
                int day = baseDay + dayOffset;

                string text = null;
                if (messages != null)
                {
                    foreach (DayMessage m in messages)
                    {
                        if (m != null && m.day == day) { text = m.message; break; }
                    }
                }
                if (string.IsNullOrEmpty(text))
                    text = string.Format(fallbackFormat, day);

                label.text = text;
            }

            // 클리어 라벨: 방금 끝난 날(기본 +0) → "Day N Cleared!".
            if (clearedLabel != null)
                clearedLabel.text = string.Format(clearedFormat, baseDay + clearedDayOffset);
        }
    }
}
