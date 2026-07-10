using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    /// <summary>
    /// 종이비행기 투사체. 지정 방향으로 직진하며 지나가는 적을 관통(스트레스 + 넉백)한다.
    /// 최대 이동거리(맵 끝)에 도달하면 사라진다. 같은 적은 한 번만 맞춘다.
    /// </summary>
    public class PaperPlane2D : MonoBehaviour
    {
        [Tooltip("이동 속도.")]
        [SerializeField] private float speed = 12f;

        [Tooltip("이 거리까지 날아가면(맵 끝) 사라진다.")]
        [SerializeField] private float maxTravelDistance = 30f;

        [Tooltip("적 감지 반경.")]
        [SerializeField] private float hitRadius = 0.4f;

        [Tooltip("적을 감지할 레이어.")]
        [SerializeField] private LayerMask enemyMask;

        [Tooltip("관통 시 적에게 주는 스트레스.")]
        [SerializeField] private float stressPerHit = 10f;

        [Tooltip("관통 시 진행 방향으로 밀어내는 넉백 세기. 0이면 없음.")]
        [SerializeField] private float knockbackForce = 5f;

        private Vector2 _dir = Vector2.right;
        private float _traveled;
        private readonly Collider2D[] _buffer = new Collider2D[16];
        private readonly HashSet<EnemyStats> _hit = new HashSet<EnemyStats>();
        private bool _sounded; // 이 비행기가 히트음을 이미 냈는지 (비행기당 1회)

        /// <summary>명중 피해를 증감한다. (타워 강화분을 발사 시 반영)</summary>
        public void AddDamage(float delta) => stressPerHit += delta;

        /// <summary>발사 방향 설정. 스프라이트도 그 방향으로 회전한다.</summary>
        public void Init(Vector2 direction)
        {
            _dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            float ang = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, ang);
        }

        private void Update()
        {
            float step = speed * Time.deltaTime;
            transform.position += (Vector3)(_dir * step);
            _traveled += step;

            PierceEnemies();

            if (_traveled >= maxTravelDistance)
                Destroy(gameObject);
        }

        /// <summary>현재 위치 주변 적을 관통. 이미 맞은 적은 제외해서 한 번만 적용.</summary>
        private void PierceEnemies()
        {
            int count = Physics2D.OverlapCircleNonAlloc(transform.position, hitRadius, _buffer, enemyMask);
            for (int i = 0; i < count; i++)
            {
                if (_buffer[i] == null) continue;
                EnemyStats stats = _buffer[i].GetComponentInParent<EnemyStats>();
                if (stats == null || stats.IsEnraged) continue;   // 분노해서 돌아가는 적은 무시
                if (!_hit.Add(stats)) continue;                   // 관통 — 같은 적 중복 방지

                // 비행기당 히트음 1회: 첫 히트만 사운드, 나머지 관통은 무음(번쩍임 유지).
                if (!_sounded)
                {
                    stats.AddStress(stressPerHit);
                    _sounded = true;
                }
                else
                {
                    stats.AddStressNoSound(stressPerHit);
                }

                if (knockbackForce > 0f)
                {
                    var steering = stats.GetComponent<EnemySteering2D>();
                    if (steering != null)
                        steering.ApplyKnockback(_dir * knockbackForce);
                }
            }
        }
    }
}
