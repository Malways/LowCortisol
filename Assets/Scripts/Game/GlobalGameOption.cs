using System;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 씬을 넘어가도 유지되는 전역 게임 옵션(싱글톤). 돈 등 씬 간 공유 데이터를 담는다.
    /// 첫 씬에 하나만 배치하면 DontDestroyOnLoad 로 살아남고, 중복 생성 시 자동 제거된다.
    /// </summary>
    public class GlobalGameOption : MonoBehaviour
    {
        public static GlobalGameOption Instance { get; private set; }

        [Tooltip("보유 돈.")]
        [SerializeField] private int money;

        [Tooltip("현재 Day (씬을 넘어가도 유지). 인터미션 복귀 시 이 값 기준으로 다음 날 진행.")]
        [SerializeField] private int day = 1;

        /// <summary>현재 보유 돈.</summary>
        public int Money => money;

        /// <summary>현재 Day (씬 간 유지되는 전역 값).</summary>
        public int Day => day;

        /// <summary>돈이 바뀔 때 호출 (인자 = 변경 후 금액). UI 갱신 등에 사용.</summary>
        public event Action<int> OnMoneyChanged;

        /// <summary>Day 가 바뀔 때 호출 (인자 = 변경 후 Day).</summary>
        public event Action<int> OnDayChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject); // 씬 재진입 등으로 중복되면 제거
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>돈을 추가한다.</summary>
        public void AddMoney(int amount)
        {
            money += amount;
            OnMoneyChanged?.Invoke(money);
        }

        /// <summary>돈을 지정 값으로 설정한다. (새 게임 시작 금액 등)</summary>
        public void SetMoney(int amount)
        {
            money = amount;
            OnMoneyChanged?.Invoke(money);
        }

        /// <summary>돈이 충분하면 소비하고 true, 부족하면 false.</summary>
        public bool SpendMoney(int amount)
        {
            if (amount < 0 || money < amount) return false;
            money -= amount;
            OnMoneyChanged?.Invoke(money);
            return true;
        }

        /// <summary>Day 를 1 늘린다. (인터미션 복귀 시 다음 날로)</summary>
        public void AdvanceDay()
        {
            day++;
            OnDayChanged?.Invoke(day);
        }

        /// <summary>Day 를 지정 값으로 설정한다. (새 게임 등)</summary>
        public void SetDay(int value)
        {
            day = value;
            OnDayChanged?.Invoke(day);
        }
    }
}
