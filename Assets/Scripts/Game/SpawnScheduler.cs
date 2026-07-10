using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// GameClock 의 Day/시각을 보고, 예약 시점에 도달하면 할당된 스포너에 직접 그룹 스폰 명령을 내린다.
    /// 예약은 Day 1~5 별 리스트로 나눠 관리하고, 각 항목이 스폰 옵션(직급/총량/동시량/딜레이)을 담는다.
    /// </summary>
    public class SpawnScheduler : MonoBehaviour
    {
        [System.Serializable]
        public class ScheduledSpawn
        {
            [Tooltip("메모용 이름 (동작에 영향 없음).")]
            public string label;

            [Header("시각")]
            [Range(9, 18)] public int hour = 9;
            [Range(0, 59)] public int minute = 0;

            [Header("스폰 명령")]
            [Tooltip("소환할 직급.")]
            public EnemyRank rank = EnemyRank.Bujang;

            [Tooltip("총 소환 수.")]
            [Min(1)] public int totalCount = 8;

            [Tooltip("한 번에 동시에 소환하는 양.")]
            [Min(1)] public int batchSize = 2;

            [Tooltip("배치 사이 소환 딜레이(초).")]
            [Min(0f)] public float delay = 0.5f;

            [Header("토스트 (선택 — 비면 안 띄움)")]
            [Tooltip("토스트 제목.")]
            public string toastTitle;

            [Tooltip("토스트 내용.")]
            [TextArea] public string toastContent;

            [HideInInspector] public bool fired;
        }

        [Tooltip("시각을 읽어올 시계. 비우면 씬에서 찾는다.")]
        [SerializeField] private GameClock clock;

        [Tooltip("스폰을 수행할 스포너. 비우면 씬에서 찾는다.")]
        [SerializeField] private EnemySpawner2D spawner;

        [Header("Day별 예약 (해당 Day에 발동)")]
        [SerializeField] private List<ScheduledSpawn> day1 = new List<ScheduledSpawn>();
        [SerializeField] private List<ScheduledSpawn> day2 = new List<ScheduledSpawn>();
        [SerializeField] private List<ScheduledSpawn> day3 = new List<ScheduledSpawn>();
        [SerializeField] private List<ScheduledSpawn> day4 = new List<ScheduledSpawn>();
        [SerializeField] private List<ScheduledSpawn> day5 = new List<ScheduledSpawn>();

        // 인덱스 0 = Day 1 … 인덱스 4 = Day 5.
        private List<ScheduledSpawn>[] _days;

        private void Awake()
        {
            if (clock == null) clock = FindObjectOfType<GameClock>();
            if (spawner == null) spawner = FindObjectOfType<EnemySpawner2D>();
            _days = new[] { day1, day2, day3, day4, day5 };
        }

        private void Update()
        {
            if (clock == null || spawner == null) return;

            for (int i = 0; i < _days.Length; i++)
            {
                int dayNum = i + 1;
                List<ScheduledSpawn> list = _days[i];
                foreach (ScheduledSpawn s in list)
                {
                    if (s.fired) continue;
                    if (HasReached(dayNum, s))
                    {
                        s.fired = true;
                        spawner.SpawnGroup(s.rank, s.totalCount, s.batchSize, s.delay); // 직접 명령

                        // 제목/내용이 있으면 토스트로 알림.
                        if ((!string.IsNullOrEmpty(s.toastTitle) || !string.IsNullOrEmpty(s.toastContent))
                            && ToastMessage.Instance != null)
                            ToastMessage.Instance.Show(s.toastTitle, s.toastContent);
                    }
                }
            }
        }

        /// <summary>현재 시계가 dayNum 의 예약 시각에 도달했는지. (해당 Day 당일에만 발동)</summary>
        private bool HasReached(int dayNum, ScheduledSpawn s)
        {
            if (clock.Day != dayNum) return false; // 다른 Day면 발동 안 함 (지나간 Day 몰아치기 방지)
            return clock.MinutesOfDay >= s.hour * 60 + s.minute;
        }
    }
}
