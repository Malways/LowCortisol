using System.Collections;
using UnityEngine;

namespace Game
{
    /// <summary>적 직급.</summary>
    public enum EnemyRank
    {
        [InspectorName("부장")] Bujang,
        [InspectorName("현장관리자")] SiteManager,
        [InspectorName("임원")] Imwon,
        [InspectorName("사장")] Sajang,
    }

    /// <summary>
    /// 적을 생성하고 경로를 주입한다. 스폰 시점/구성은 SpawnScheduler 가 SpawnGroup 을 호출해 결정한다.
    /// 경로는 pathParent 의 자식들을 순서대로(계층 순) 사용한다.
    /// </summary>
    public class EnemySpawner2D : MonoBehaviour
    {
        [Header("적 (직급별 프리팹 — 각 직급 안에서 바리에이션 무작위)")]
        [Tooltip("부장님 프리팹들.")]
        [SerializeField] private EnemySteering2D[] bujangPrefabs;

        [Tooltip("현장관리자 프리팹들.")]
        [SerializeField] private EnemySteering2D[] siteManagerPrefabs;

        [Tooltip("임원 프리팹들.")]
        [SerializeField] private EnemySteering2D[] imwonPrefabs;

        [Tooltip("사장 프리팹들.")]
        [SerializeField] private EnemySteering2D[] sajangPrefabs;

        [Header("경로")]
        [Tooltip("이 오브젝트의 자식 웨이포인트들을 순서대로 경로로 사용한다.")]
        [SerializeField] private Transform pathParent;

        [Tooltip("시작 지점이 겹치지 않도록 스폰 위치에 주는 랜덤 반경.")]
        [SerializeField] private float spawnScatter = 0.3f;

        [Tooltip("Day 비례 난이도에 쓸 시계. 비우면 씬에서 찾는다.")]
        [SerializeField] private GameClock clock;

        // pathParent 자식들을 캐싱한 경로. 모든 적이 공유한다.
        private Transform[] _path;

        private void Awake()
        {
            BuildPath();
            if (clock == null) clock = FindObjectOfType<GameClock>();
        }

        /// <summary>pathParent 의 자식을 계층 순서 그대로 경로 배열로 만든다.</summary>
        private void BuildPath()
        {
            if (pathParent == null)
            {
                Debug.LogError("[EnemySpawner2D] pathParent 가 지정되지 않았습니다.", this);
                _path = new Transform[0];
                return;
            }

            int count = pathParent.childCount;
            _path = new Transform[count];
            for (int i = 0; i < count; i++)
                _path[i] = pathParent.GetChild(i); // 자식은 계층에 보이는 순서대로 반환된다

            if (count < 2)
                Debug.LogWarning("[EnemySpawner2D] 웨이포인트가 2개 미만입니다.", this);
        }

        /// <summary>
        /// 지정 직급의 적을 총 total 마리, 한 번에 batchSize 마리씩, 배치 사이 delay 초 간격으로 스폰.
        /// (스케줄러에서 호출)
        /// </summary>
        public void SpawnGroup(EnemyRank rank, int total, int batchSize, float delay)
        {
            StartCoroutine(SpawnGroupRoutine(rank, total, batchSize, delay));
        }

        private IEnumerator SpawnGroupRoutine(EnemyRank rank, int total, int batchSize, float delay)
        {
            EnemySteering2D[] pool = RankArray(rank);
            if (pool == null || pool.Length == 0)
            {
                Debug.LogWarning($"[EnemySpawner2D] {rank} 프리팹이 비어 있습니다.", this);
                yield break;
            }

            batchSize = Mathf.Max(1, batchSize);
            var wait = new WaitForSeconds(delay);

            int spawned = 0;
            while (spawned < total)
            {
                int batch = Mathf.Min(batchSize, total - spawned); // 동시 소환량
                for (int i = 0; i < batch; i++)
                    SpawnPrefab(pool[Random.Range(0, pool.Length)]); // 직급 내 바리에이션
                spawned += batch;

                if (spawned < total)
                    yield return wait; // 소환 딜레이
            }
        }

        /// <summary>지정 프리팹을 첫 웨이포인트 근처에 흩어서 생성하고 경로를 주입한다.</summary>
        private void SpawnPrefab(EnemySteering2D prefab)
        {
            if (prefab == null || _path == null || _path.Length == 0)
                return;

            // 첫 웨이포인트 근처에서 살짝 흩어서 생성 — 겹쳐서 끼는 것 방지.
            Vector2 origin = _path[0].position;
            Vector2 pos = origin + Random.insideUnitCircle * spawnScatter;

            EnemySteering2D enemy = Instantiate(prefab, pos, Quaternion.identity);
            enemy.GetComponent<PathFollower2D>().SetPath(_path); // 경로 주입

            // Day 비례 MaxStress: 날짜당 1.4배 복리. (Day1=×1, Day2=×1.4, Day3=×1.96 … Day5≈×3.84)
            if (clock != null)
            {
                var stats = enemy.GetComponent<EnemyStats>();
                if (stats != null)
                    stats.ScaleMaxStress(Mathf.Pow(1.4f, clock.Day - 1));
            }
        }

        /// <summary>직급에 해당하는 프리팹 배열.</summary>
        private EnemySteering2D[] RankArray(EnemyRank rank)
        {
            switch (rank)
            {
                case EnemyRank.Bujang:      return bujangPrefabs;
                case EnemyRank.SiteManager: return siteManagerPrefabs;
                case EnemyRank.Imwon:       return imwonPrefabs;
                case EnemyRank.Sajang:      return sajangPrefabs;
                default:                    return null;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (pathParent == null) return;
            Gizmos.color = Color.green;
            for (int i = 0; i < pathParent.childCount; i++)
            {
                Transform wp = pathParent.GetChild(i);
                Gizmos.DrawWireSphere(wp.position, 0.25f);
                if (i + 1 < pathParent.childCount)
                    Gizmos.DrawLine(wp.position, pathParent.GetChild(i + 1).position);
            }
        }
    }
}
