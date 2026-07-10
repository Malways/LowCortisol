using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

namespace Game
{
    /// <summary>
    /// 기본 타워. 사거리 안에서 경로를 가장 많이 진행한(가장 앞선) 적을 조준해 서류를 발사한다.
    /// 도주/분노(IsEnraged) 상태의 적은 대상에서 제외한다.
    /// </summary>
    public class NormalTower : MonoBehaviour, ITooltipTarget, ITowerRange, ISellableTower, IUpgradableTower, ILunchBuffable
    {
        [Header("정보 (툴팁 표시)")]
        [SerializeField] private string towerName = "결재 타워";
        [TextArea]
        [SerializeField] private string description = "가장 앞선 직원에게 서류를 던진다.";

        [Header("업그레이드")]
        [Tooltip("업그레이드 단계 (기본 0).")]
        [SerializeField] private int upgradeLevel = 0;

        [Header("공격")]
        [Tooltip("사거리.")]
        [SerializeField] private float range = 4f;

        [Tooltip("발사 간격(초).")]
        [SerializeField] private float fireInterval = 1f;

        [Tooltip("한 번 발사할 때 생성하는 투사체 수.")]
        [Min(1)]
        [SerializeField] private int shotsPerFire = 1;

        [Tooltip("기본 부여 피해량. 실제 피해 = 기본 + 추가(업그레이드).")]
        [SerializeField] private float baseDamage = 4f;

        [Tooltip("연사 시 발사 사이 간격(초).")]
        [SerializeField] private float shotDelay = 0.05f;

        [Tooltip("적을 감지할 레이어.")]
        [SerializeField] private LayerMask enemyMask;

        [Tooltip("발사할 서류 프리팹.")]
        [SerializeField] private Document2D documentPrefab;

        [Header("사운드")]
        [Tooltip("서류 발사 시 재생할 사운드.")]
        [SerializeField] private AudioClip fireSound;

        [Range(0f, 1f)]
        [SerializeField] private float fireVolume = 0.5f;

        private readonly Collider2D[] _buffer = new Collider2D[32];
        private float _timer;
        private ObjectPool<Document2D> _pool;
        private int _extraDamage; // 업그레이드로 누적된 추가 피해량 (기본 0)

        // ITowerRange — 호버 사거리 표시.
        public float Range => range;
        public Vector3 Center => transform.position;

        private void Awake()
        {
            _pool = new ObjectPool<Document2D>(
                createFunc: () =>
                {
                    Document2D doc = Instantiate(documentPrefab);
                    doc.transform.SetParent(transform, true); // 자식으로(판매 시 함께 제거)하되 프리팹 월드 스케일 유지
                    doc.SetPool(_pool);
                    return doc;
                },
                actionOnGet: doc => doc.gameObject.SetActive(true),
                actionOnRelease: doc => doc.gameObject.SetActive(false),
                actionOnDestroy: doc => { if (doc != null) Destroy(doc.gameObject); },
                collectionCheck: false,
                defaultCapacity: 10,
                maxSize: 100);
        }

        private void Update()
        {
            if (GameClock.AttacksPaused) return; // 점심·퇴근 후엔 쉼

            _timer += Time.deltaTime;
            if (_timer < fireInterval) return;
            _timer -= fireInterval;

            EnemySteering2D target = FindFrontmostValid();
            if (target != null)
                StartCoroutine(FireVolley(target));
        }

        /// <summary>같은 선두 타겟에게 shotDelay 간격으로 shotsPerFire 발 발사.</summary>
        private IEnumerator FireVolley(EnemySteering2D target)
        {
            for (int i = 0; i < shotsPerFire; i++)
            {
                if (target == null) yield break; // 타겟 소멸 시 중단
                Fire(target);

                if (i < shotsPerFire - 1)
                    yield return new WaitForSeconds(shotDelay);
            }
        }

        /// <summary>사거리 내에서 도주/분노가 아닌 적 중 경로 진행도가 가장 높은 적.</summary>
        private EnemySteering2D FindFrontmostValid()
        {
            int count = Physics2D.OverlapCircleNonAlloc(transform.position, range, _buffer, enemyMask);

            EnemySteering2D best = null;
            float bestProgress = float.NegativeInfinity;

            for (int i = 0; i < count; i++)
            {
                if (_buffer[i] == null) continue;

                var steer = _buffer[i].GetComponentInParent<EnemySteering2D>();
                if (steer == null || steer.IsEnraged) continue; // 도주/분노 제외

                var path = _buffer[i].GetComponentInParent<PathFollower2D>();
                if (path == null) continue;

                if (path.PathProgress > bestProgress)
                {
                    bestProgress = path.PathProgress;
                    best = steer;
                }
            }

            return best;
        }

        private void Fire(EnemySteering2D target)
        {
            if (documentPrefab == null) return;

            Document2D doc = _pool.Get();           // 풀에서 재사용
            doc.transform.position = transform.position; // 타워 자신 위치에서 발사
            doc.Init(target.transform);             // 상태 초기화
            doc.SetDamage(baseDamage + _extraDamage); // 기본 4 + 업그레이드 추가 피해량

            if (fireSound != null)
            {
                if (SfxManager.Instance != null)
                    SfxManager.Instance.PlayOneShot(fireSound, fireVolume);
                else
                    AudioSource.PlayClipAtPoint(fireSound, transform.position, fireVolume);
            }
        }

        public string GetTooltipText() =>
            TowerTooltip.Format(towerName, description, upgradeLevel);

        // ISellableTower — 판매액은 업그레이드마다 +50.
        public int SellValue => TowerTooltip.SellValue(upgradeLevel);

        // IUpgradableTower — 판단·결제는 마스터가, 실행만 DoUpgrade.
        public bool CanUpgrade => upgradeLevel < TowerTooltip.MaxUpgradeLevel;
        public int NextUpgradeCost => TowerTooltip.UpgradeCost(upgradeLevel);

        // ILunchBuffable — 점심 상점: [0] 탄환 +day, [1] 피해 +day (각각 별도 옵션).
        public TowerKind Kind => TowerKind.Normal;
        public int LunchBuffCount => 2;
        public void ApplyLunchUpgrade(int variant, int day)
        {
            if (variant == 0) shotsPerFire += day; // 탄환 개수 +day
            else _extraDamage += day;              // 피해량 +day
        }

        /// <summary>결제 완료 후 실제 업그레이드 — 레벨 +1 후 효과 적용.</summary>
        public void DoUpgrade()
        {
            upgradeLevel++;
            ApplyUpgrade();
        }

        /// <summary>업그레이드마다 투사체 개수 +1, 추가 피해량 +1.</summary>
        private void ApplyUpgrade()
        {
            shotsPerFire++;   // 투사체 개수 +1
            _extraDamage++;   // 추가 피해량 +1 (발사 시 baseDamage 에 더해짐)
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, range);
        }
    }
}
