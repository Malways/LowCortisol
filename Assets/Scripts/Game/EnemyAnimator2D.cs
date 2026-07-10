using UnityEngine;

namespace Game
{
    /// <summary>
    /// 이동 방향에 따라 걷기 스프라이트를 루프 재생한다.
    /// 아래/위/왼쪽 프레임을 각각 가지고, 오른쪽은 왼쪽 프레임을 좌우 반전해서 사용한다.
    /// 실제 이동 방향은 Rigidbody2D 의 속도에서 읽으므로 넉백·미끄러짐에도 자연스럽게 반응한다.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyAnimator2D : MonoBehaviour
    {
        private enum Facing { Down, Up, Side }

        [Header("걷기 스프라이트 (프레임 순서대로)")]
        [SerializeField] private Sprite[] walkDown;
        [SerializeField] private Sprite[] walkUp;
        [Tooltip("왼쪽으로 걷는 프레임. 오른쪽은 이걸 좌우 반전해서 쓴다.")]
        [SerializeField] private Sprite[] walkLeft;

        [Header("설정")]
        [Tooltip("초당 프레임 수 (애니메이션 속도).")]
        [SerializeField] private float framesPerSecond = 8f;

        [Tooltip("이 속도 미만이면 정지로 간주해 애니메이션을 멈춘다.")]
        [SerializeField] private float idleSpeedThreshold = 0.05f;

        private SpriteRenderer _sr;
        private Rigidbody2D _rb;

        private Facing _facing = Facing.Down;
        private bool _faceRight;      // Side 상태에서 오른쪽을 향하는지 (좌우 반전 여부)
        private float _frameTimer;
        private int _frameIndex;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _rb = GetComponent<Rigidbody2D>();
        }

        private bool _paused;

        /// <summary>애니메이션 일시정지. 켜면 이동 여부와 무관하게 첫 프레임으로 고정. (도움 중 등)</summary>
        public void SetPaused(bool paused) => _paused = paused;

        private void Update()
        {
            Vector2 v = _rb.linearVelocity;

            // 일시정지 또는 거의 멈춘 상태: 현재 방향의 첫 프레임으로 고정(서 있는 모습).
            if (_paused || v.sqrMagnitude < idleSpeedThreshold * idleSpeedThreshold)
            {
                _frameIndex = 0;
                _frameTimer = 0f;
                ApplyFrame();
                return;
            }

            UpdateFacing(v);
            Advance();
        }

        /// <summary>속도의 주된 축으로 바라보는 방향을 정한다.</summary>
        private void UpdateFacing(Vector2 v)
        {
            if (Mathf.Abs(v.x) > Mathf.Abs(v.y))
            {
                _facing = Facing.Side;
                _faceRight = v.x > 0f; // 오른쪽이면 반전
            }
            else
            {
                _facing = v.y > 0f ? Facing.Up : Facing.Down;
            }
        }

        /// <summary>프레임 타이머를 진행시켜 루프한다.</summary>
        private void Advance()
        {
            Sprite[] frames = CurrentFrames();
            if (frames == null || frames.Length == 0) return;

            _frameTimer += Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(0.01f, framesPerSecond);
            while (_frameTimer >= frameDuration)
            {
                _frameTimer -= frameDuration;
                _frameIndex = (_frameIndex + 1) % frames.Length;
            }
            ApplyFrame();
        }

        private void ApplyFrame()
        {
            Sprite[] frames = CurrentFrames();
            if (frames == null || frames.Length == 0) return;

            _frameIndex = Mathf.Clamp(_frameIndex, 0, frames.Length - 1);
            _sr.sprite = frames[_frameIndex];

            // 오른쪽 걷기 = 왼쪽 프레임을 좌우 반전. 그 외에는 반전 없음.
            _sr.flipX = _facing == Facing.Side && _faceRight;
        }

        /// <summary>재생 속도(FPS)에 배율을 곱한다. 광폭화 등에서 애니메이션을 빠르게 할 때 사용.</summary>
        public void MultiplySpeed(float multiplier)
        {
            framesPerSecond *= multiplier;
        }

        private Sprite[] CurrentFrames()
        {
            switch (_facing)
            {
                case Facing.Up:   return walkUp;
                case Facing.Side: return walkLeft;
                default:          return walkDown;
            }
        }
    }
}
