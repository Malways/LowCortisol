using UnityEngine;
using UnityEngine.Pool;

namespace Game
{
    /// <summary>
    /// 서류 투사체. 지정한 적을 유도(homing)로 쫓아가 맞히면 스트레스 + 넉백을 준다.
    /// 대상이 사라지면 마지막 방향으로 직진하다 수명이 다하면 소멸. 오브젝트 풀로 재사용된다.
    /// </summary>
    public class Document2D : MonoBehaviour
    {
        [Header("1단계 — 제어점으로 감속 이동")]
        [Tooltip("소환 시 향하는 제어점의 무작위 오프셋 범위 (±값, XY).")]
        [SerializeField] private float controlScatter = 3f;

        [Tooltip("제어점을 향한 초기 속도.")]
        [SerializeField] private float launchSpeed = 14f;

        [Tooltip("제어점에 가까울수록 감속하는 정도. (속도 = 거리 × 이 값)")]
        [SerializeField] private float decelFactor = 4f;

        [Tooltip("제어점 근처 최소 속도 (완전히 멈추지 않게).")]
        [SerializeField] private float minSpeed = 1.5f;

        [Tooltip("제어점에 이 거리 안에 들면 미사일 단계로 전환.")]
        [SerializeField] private float controlArriveRadius = 0.2f;

        [Header("2단계 — 미사일처럼 적으로 가속")]
        [Tooltip("최고 속도.")]
        [SerializeField] private float missileMaxSpeed = 18f;

        [Tooltip("가속도.")]
        [SerializeField] private float missileAccel = 45f;

        [Header("명중/기타")]
        [Tooltip("적에 이 거리 안에 들어오면 명중.")]
        [SerializeField] private float hitRadius = 0.3f;

        [Tooltip("명중 시 주는 스트레스.")]
        [SerializeField] private float stressPerHit = 8f;

        [Tooltip("명중 시 진행 방향으로 밀어내는 넉백. 0이면 없음.")]
        [SerializeField] private float knockbackForce = 3f;

        [Tooltip("이 시간까지 못 맞히면 소멸(초).")]
        [SerializeField] private float maxLifetime = 3f;

        [Tooltip("발사 시 이 중 하나를 무작위로 표시.")]
        [SerializeField] private Sprite[] sprites;

        private SpriteRenderer _sr;
        private Transform _target;
        private Vector2 _dir = Vector2.right;
        private Vector2 _controlPoint;
        private bool _homing;   // false=제어점으로, true=미사일(적으로)
        private float _speed;
        private float _life;
        private IObjectPool<Document2D> _pool;

        private void Awake() => _sr = GetComponent<SpriteRenderer>();

        /// <summary>이 투사체를 관리할 풀 지정. (생성 시 1회)</summary>
        public void SetPool(IObjectPool<Document2D> pool) => _pool = pool;

        /// <summary>명중 시 줄 피해량(스트레스)을 설정. 발사 직전 타워가 지정한다.</summary>
        public void SetDamage(float damage) => stressPerHit = damage;

        /// <summary>쫓아갈 대상 설정. 풀에서 꺼낼 때마다 호출해 상태를 초기화한다.</summary>
        public void Init(Transform target)
        {
            _target = target;
            _life = 0f;
            _homing = false;
            _speed = launchSpeed;

            // 소환 위치 기준 ±controlScatter 무작위 제어점.
            _controlPoint = (Vector2)transform.position +
                new Vector2(Random.Range(-controlScatter, controlScatter),
                            Random.Range(-controlScatter, controlScatter));

            // 발사마다 무작위 서류 이미지.
            if (_sr != null && sprites != null && sprites.Length > 0)
                _sr.sprite = sprites[Random.Range(0, sprites.Length)];

            _dir = (_controlPoint - (Vector2)transform.position).normalized;
            FaceDir();
        }

        private void Update()
        {
            _life += Time.deltaTime;
            if (_life >= maxLifetime)
            {
                Release();
                return;
            }

            Vector2 pos = transform.position;

            if (!_homing)
            {
                // 1단계: 제어점으로 이동하며 가까울수록 감속.
                Vector2 toControl = _controlPoint - pos;
                float dist = toControl.magnitude;
                if (dist > 0.0001f) _dir = toControl / dist;

                _speed = Mathf.Clamp(dist * decelFactor, minSpeed, launchSpeed);

                if (dist <= controlArriveRadius)
                    _homing = true; // 제어점 도착 → 미사일 단계
            }
            else
            {
                // 2단계: 적으로 유도하며 가속(미사일).
                if (_target != null)
                {
                    Vector2 to = (Vector2)_target.position - pos;
                    if (to.sqrMagnitude > 0.0001f) _dir = to.normalized;

                    if (to.sqrMagnitude <= hitRadius * hitRadius)
                    {
                        Hit(_target);
                        return;
                    }
                }
                _speed = Mathf.MoveTowards(_speed, missileMaxSpeed, missileAccel * Time.deltaTime);
            }

            FaceDir();
            transform.position += (Vector3)(_dir * _speed * Time.deltaTime);
        }

        private void Hit(Transform target)
        {
            var stats = target.GetComponentInParent<EnemyStats>();
            if (stats != null) stats.AddStress(stressPerHit);

            if (knockbackForce > 0f)
            {
                var steer = target.GetComponentInParent<EnemySteering2D>();
                if (steer != null) steer.ApplyKnockback(_dir * knockbackForce);
            }

            Release();
        }

        private void Release()
        {
            if (_pool != null) _pool.Release(this);
            else Destroy(gameObject); // 풀 없이 쓰면 그냥 파괴
        }

        private void FaceDir()
        {
            float ang = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, ang);
        }
    }
}
