using UnityEngine;

namespace Game
{
    /// <summary>
    /// 근처 적들과 서로 밀어내는 벡터를 계산한다 (뭉침 방지).
    /// 적이 ~50 마리 수준이라 공간 분할 없이 OverlapCircle 로 충분하다.
    /// </summary>
    public class Separation2D : MonoBehaviour
    {
        [Header("일반 분산 (적끼리 뭉침 방지)")]
        [Tooltip("이 반경 안의 다른 적을 밀어낸다.")]
        [SerializeField] private float radius = 0.8f;

        [Tooltip("다른 적을 감지할 레이어 (적 전용 레이어 권장).")]
        [SerializeField] private LayerMask enemyMask;

        [Header("회피 대상 (EnemyStats 호칭으로 감지 — 더 넓고 강하게 피함)")]
        [Tooltip("이 호칭을 가진 대상을 피해간다. (EnemyStats.Title 과 비교, 예: \"사장\")")]
        [SerializeField] private string avoidTitle = "사장";

        [Tooltip("회피 반경. 이 거리부터 진작 비켜서 돌아간다.")]
        [SerializeField] private float avoidRadius = 2f;

        [Tooltip("회피 세기. 일반 분산보다 크게 둬야 확실히 피해간다.")]
        [SerializeField] private float avoidWeight = 4f;

        // 매 프레임 할당을 피하기 위한 재사용 버퍼.
        private readonly Collider2D[] _buffer = new Collider2D[16];

        /// <summary>
        /// 주변 적 + 회피 대상으로부터 멀어지는 방향의 정규화 벡터. 근처에 아무도 없으면 0.
        /// 가까울수록, 그리고 회피 대상일수록 더 강하게 밀어낸다.
        /// </summary>
        public Vector2 Compute()
        {
            Vector2 push = Vector2.zero;

            // 일반 적끼리 분산. (호칭 필터 없음 — 모든 적)
            Accumulate(radius, 1f, null, ref push);

            // 지정 호칭(사장 등)을 가진 대상은 더 넓은 반경 + 강한 가중치로 피함.
            if (avoidRadius > 0f && !string.IsNullOrEmpty(avoidTitle))
                Accumulate(avoidRadius, avoidWeight, avoidTitle, ref push);

            return push == Vector2.zero ? Vector2.zero : push.normalized;
        }

        /// <summary>
        /// enemyMask 안에서 반경 r 의 대상들로부터 멀어지는 힘을 weight 만큼 push 에 누적.
        /// titleFilter 가 있으면 EnemyStats.Title 이 일치하는 대상만 대상으로 한다.
        /// </summary>
        private void Accumulate(float r, float weight, string titleFilter, ref Vector2 push)
        {
            int count = Physics2D.OverlapCircleNonAlloc(transform.position, r, _buffer, enemyMask);
            for (int i = 0; i < count; i++)
            {
                Collider2D other = _buffer[i];
                if (other == null || other.transform == transform) continue; // 자기 자신 제외

                if (titleFilter != null)
                {
                    var stats = other.GetComponentInParent<EnemyStats>();
                    if (stats == null || stats.Title != titleFilter) continue; // 호칭 필터
                }

                Vector2 away = (Vector2)(transform.position - other.transform.position);
                float dist = away.magnitude;
                if (dist < 0.0001f)
                {
                    // 정확히 겹친 경우: 임의 방향으로 살짝 밀어 교착 해소.
                    push += Random.insideUnitCircle.normalized * weight;
                    continue;
                }

                // 거리에 반비례 — 가까울수록 강하게.
                push += away / dist * ((1f - Mathf.Clamp01(dist / r)) * weight);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, radius);
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, avoidRadius);
        }
    }
}
