using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 종이비행기 타워. fireInterval 마다 적이 있는 무작위 방향을 골라 예고 이펙트를 보여준 뒤,
    /// 그 방향으로 맵 끝까지 관통하는 종이비행기를 발사한다. 범위 내 적이 없으면 그 주기는 건너뛴다.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class PaperPlaneTower2D : MonoBehaviour, ITooltipTarget, ITowerRange, ISellableTower, IUpgradableTower, ILunchBuffable
    {
        [Header("정보 (툴팁 표시)")]
        [SerializeField] private string towerName = "종이비행기 타워";
        [TextArea]
        [SerializeField] private string description = "적 방향으로 종이비행기를 관통 발사한다.";

        [Header("업그레이드")]
        [Tooltip("업그레이드 단계 (기본 0).")]
        [SerializeField] private int upgradeLevel = 0;

        [Header("발사")]
        [Tooltip("발사 주기(초).")]
        [SerializeField] private float fireInterval = 3f;

        [Tooltip("예고 이펙트 지속 시간(초). 이후 발사.")]
        [SerializeField] private float telegraphDuration = 0.8f;

        [Tooltip("발사할 종이비행기 프리팹.")]
        [SerializeField] private PaperPlane2D planePrefab;

        [Tooltip("이 반경 안의 적을 조준 후보로 삼는다.")]
        [SerializeField] private float targetRange = 8f;

        [Tooltip("적을 감지할 레이어.")]
        [SerializeField] private LayerMask enemyMask;

        [Header("연사 (본체 후 추가 발사)")]
        [Tooltip("본체 외에 추가로 쏠 개수.")]
        [SerializeField] private int extraPlaneCount = 2;

        [Tooltip("추가 발사의 각도 흩뿌림(± 도).")]
        [SerializeField] private float spreadAngle = 10f;

        [Tooltip("조준선이 하나씩 나타나는 간격 = 연사 간격(초).")]
        [SerializeField] private float burstInterval = 0.05f;

        [Header("예고 이펙트 (LineRenderer)")]
        [Tooltip("조준선으로 쓸 LineRenderer. 비우면 시각 예고 생략(발사는 정상).")]
        [SerializeField] private LineRenderer telegraph;

        [Tooltip("예고 조준선 길이.")]
        [SerializeField] private float telegraphLength = 15f;

        [Tooltip("예고 색.")]
        [SerializeField] private Color telegraphColor = new Color(1f, 0f, 0f, 0.6f);

        [Tooltip("초당 깜빡임 횟수.")]
        [SerializeField] private float blinkPerSecond = 6f;

        [Tooltip("경고선이 나타날 때 재생할 사운드.")]
        [SerializeField] private AudioClip warningSound;

        [Tooltip("종이비행기 발사 시 재생할 사운드.")]
        [SerializeField] private AudioClip fireSound;

        private readonly Collider2D[] _buffer = new Collider2D[32];
        private readonly List<Transform> _candidates = new List<Transform>(); // 조준 후보(분노 제외)
        private readonly List<LineRenderer> _lines = new List<LineRenderer>(); // 광선별 개별 LineRenderer
        private AudioSource _audio;
        private float _extraDamage; // 점심 상점 강화로 누적된 추가 피해 (기본 0)

        // ITowerRange — 호버 시 공유 인디케이터가 이 값으로 원을 그린다.
        public float Range => targetRange;
        public Vector3 Center => transform.position;

        private void Awake()
        {
            _audio = GetComponent<AudioSource>();

            if (telegraph != null)
            {
                telegraph.useWorldSpace = true;
                telegraph.positionCount = 2;
                telegraph.widthMultiplier *= 0.5f; // 경고선 두께를 현재의 절반으로 (복제 라인도 이 값을 상속)
                telegraph.enabled = false;
            }
        }

        /// <summary>index 번째 광선용 LineRenderer 확보. 0번은 할당된 telegraph, 나머지는 복제.</summary>
        private LineRenderer GetLine(int index)
        {
            while (_lines.Count <= index)
            {
                LineRenderer lr = _lines.Count == 0
                    ? telegraph
                    : Instantiate(telegraph, telegraph.transform.parent);
                lr.useWorldSpace = true;
                lr.positionCount = 2;
                lr.enabled = false;
                _lines.Add(lr);
            }
            return _lines[index];
        }

        private void OnEnable() => StartCoroutine(Loop());
        private void OnDisable() => StopAllCoroutines();

        private IEnumerator Loop()
        {
            var wait = new WaitForSeconds(fireInterval);
            while (true)
            {
                yield return wait;

                if (GameClock.AttacksPaused) continue; // 점심·퇴근 후엔 발사 안 함

                if (TryPickEnemyDirection(out Vector2 dir))
                    yield return FireBurst(dir);  // 각 발사마다 예고 후 발사
            }
        }

        /// <summary>범위 내 무작위 적(분노 상태 제외)의 방향을 구한다. 대상이 없으면 false.</summary>
        private bool TryPickEnemyDirection(out Vector2 dir)
        {
            dir = Vector2.zero;

            int count = Physics2D.OverlapCircleNonAlloc(transform.position, targetRange, _buffer, enemyMask);
            if (count == 0) return false;

            // 분노해서 돌아가는 적은 조준 후보에서 제외.
            _candidates.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider2D c = _buffer[i];
                if (c == null) continue;
                EnemyStats stats = c.GetComponentInParent<EnemyStats>();
                if (stats != null && stats.IsEnraged) continue;
                _candidates.Add(c.transform);
            }
            if (_candidates.Count == 0) return false;

            Transform pick = _candidates[Random.Range(0, _candidates.Count)];
            Vector2 to = (Vector2)pick.position - (Vector2)transform.position;
            if (to.sqrMagnitude < 0.0001f) return false;

            dir = to.normalized;
            return true;
        }

        /// <summary>
        /// 발사할 모든 방향을 정한 뒤, 조준선을 burstInterval 간격으로 하나씩 순서대로 띄우고,
        /// 잠깐 유지한 다음 같은 간격으로 순서대로 연사한다.
        /// </summary>
        private IEnumerator FireBurst(Vector2 baseDir)
        {
            // 방향 미리 결정: 본체(정확) + 추가(±spreadAngle 무작위).
            int total = 1 + Mathf.Max(0, extraPlaneCount);
            Vector2[] dirs = new Vector2[total];
            dirs[0] = baseDir;
            for (int i = 1; i < total; i++)
                dirs[i] = Rotate(baseDir, Random.Range(-spreadAngle, spreadAngle));

            // 조준선을 하나씩 순서대로 띄우며 예고. (광선마다 개별 LineRenderer)
            if (telegraph != null)
            {
                for (int shown = 1; shown <= total; shown++)
                {
                    ShowRay(shown - 1, dirs[shown - 1]);
                    SetLinesAlpha(1f, shown);
                    if (shown < total)
                        yield return new WaitForSeconds(burstInterval);
                }

                // 잠깐 깜빡이며 유지.
                float t = 0f;
                while (t < telegraphDuration)
                {
                    t += Time.deltaTime;
                    SetLinesAlpha(Mathf.Abs(Mathf.Sin(t * blinkPerSecond * Mathf.PI)), total);
                    yield return null;
                }
                HideLines();
            }
            else
            {
                yield return new WaitForSeconds(telegraphDuration);
            }

            // 순서대로 연사.
            for (int i = 0; i < total; i++)
            {
                FireOne(dirs[i]);
                if (i < total - 1 && burstInterval > 0f)
                    yield return new WaitForSeconds(burstInterval);
            }
        }

        /// <summary>index 번째 광선을 dir 방향으로 표시.</summary>
        private void ShowRay(int index, Vector2 dir)
        {
            LineRenderer lr = GetLine(index);
            Vector3 origin = transform.position;
            lr.SetPosition(0, origin);
            lr.SetPosition(1, origin + (Vector3)(dir * telegraphLength));
            lr.enabled = true;

            if (warningSound != null)
                _audio.PlayOneShot(warningSound, 0.3f); // 경고선 등장 시 사운드
        }

        /// <summary>앞에서부터 count 개 광선의 알파를 설정.</summary>
        private void SetLinesAlpha(float a, int count)
        {
            Color c = telegraphColor;
            c.a = telegraphColor.a * a;
            for (int i = 0; i < count && i < _lines.Count; i++)
            {
                _lines[i].startColor = c;
                _lines[i].endColor = c;
            }
        }

        private void HideLines()
        {
            foreach (LineRenderer lr in _lines)
                if (lr != null) lr.enabled = false;
        }

        private void FireOne(Vector2 dir)
        {
            if (planePrefab == null) return;
            PaperPlane2D plane = Instantiate(planePrefab, transform.position, Quaternion.identity);
            plane.transform.SetParent(transform, true); // 자식으로(판매 시 함께 제거)하되 프리팹 월드 스케일 유지
            plane.Init(dir);
            if (_extraDamage != 0f) plane.AddDamage(_extraDamage); // 점심 상점 강화분 반영

            if (fireSound != null)
                _audio.PlayOneShot(fireSound, 0.3f); // 발사 시 사운드
        }

        /// <summary>벡터를 deg 도만큼 회전.</summary>
        private static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        public string GetTooltipText() =>
            TowerTooltip.Format(towerName, description, upgradeLevel);

        // ISellableTower — 판매액은 업그레이드마다 +50.
        public int SellValue => TowerTooltip.SellValue(upgradeLevel);

        // IUpgradableTower — 판단·결제는 마스터가, 실행만 DoUpgrade.
        public bool CanUpgrade => upgradeLevel < TowerTooltip.MaxUpgradeLevel;
        public int NextUpgradeCost => TowerTooltip.UpgradeCost(upgradeLevel);

        // ILunchBuffable — 점심 상점: [0] 피해 +day, [1] 비행기 +day (각각 별도 옵션).
        public TowerKind Kind => TowerKind.PaperPlane;
        public int LunchBuffCount => 2;
        public void ApplyLunchUpgrade(int variant, int day)
        {
            if (variant == 0) _extraDamage += day;   // 피해량 +day
            else extraPlaneCount += day;             // 비행기 개수 +day
        }

        /// <summary>결제 완료 후 실제 업그레이드 — 레벨 +1 후 효과 적용.</summary>
        public void DoUpgrade()
        {
            upgradeLevel++;
            ApplyUpgrade();
        }

        /// <summary>업그레이드마다 사거리 +1, 추가 비행기 +1대.</summary>
        private void ApplyUpgrade()
        {
            targetRange += 1f;     // 조준 사거리 +1 (호버 원도 반영)
            extraPlaneCount += 1;  // 추가 발사 비행기 +1
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, targetRange);
        }
    }
}
