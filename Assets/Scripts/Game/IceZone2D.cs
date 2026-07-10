using UnityEngine;

namespace Game
{
    /// <summary>
    /// 트리거 영역에 들어온 Rigidbody2D 의 마찰(linearDamping)을 낮춰 빙판처럼 미끄러지게 한다.
    /// 나갈 때 원래 값으로 복구한다. Collider2D 를 Is Trigger 로 설정해서 사용.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class IceZone2D : MonoBehaviour
    {
        [Tooltip("빙판 위에서 적용할 마찰 값. 낮을수록 더 미끄럽다.")]
        [SerializeField] private float iceLinearDamping = 0.3f;

        private void Reset()
        {
            // 편의를 위해 콜라이더를 자동으로 트리거로.
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.attachedRigidbody == null) return;
            var slip = other.GetComponent<IceSlipState>() ?? other.gameObject.AddComponent<IceSlipState>();
            slip.Enter(iceLinearDamping);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.attachedRigidbody == null) return;
            var slip = other.GetComponent<IceSlipState>();
            if (slip != null) slip.Exit();
        }
    }

    /// <summary>
    /// 빙판 진입 전의 원래 마찰 값을 기억했다가 복구한다.
    /// 여러 빙판이 겹쳐도 참조 카운트로 안전하게 처리한다.
    /// </summary>
    public class IceSlipState : MonoBehaviour
    {
        private Rigidbody2D _rb;
        private float _originalDamping;
        private int _zoneCount;

        private void Awake() => _rb = GetComponent<Rigidbody2D>();

        public void Enter(float iceDamping)
        {
            if (_zoneCount == 0)
                _originalDamping = _rb.linearDamping; // 첫 진입 시에만 원래 값 저장
            _zoneCount++;
            _rb.linearDamping = iceDamping;
        }

        public void Exit()
        {
            _zoneCount = Mathf.Max(0, _zoneCount - 1);
            if (_zoneCount == 0)
                _rb.linearDamping = _originalDamping; // 모든 빙판을 벗어나면 복구
        }
    }
}
