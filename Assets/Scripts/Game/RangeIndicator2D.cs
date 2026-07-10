using UnityEngine;

namespace Game
{
    /// <summary>
    /// 사거리 원을 그리는 공유 인디케이터 (씬에 하나). 호버한 타워의 위치·반경으로 원을 그린다.
    /// 타워마다 LineRenderer 를 두지 않고 이 하나를 재사용한다.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class RangeIndicator2D : MonoBehaviour
    {
        public static RangeIndicator2D Instance { get; private set; }

        [Tooltip("원을 그릴 분할 수.")]
        [SerializeField] private int segments = 48;

        private LineRenderer _lr;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _lr = GetComponent<LineRenderer>();
            _lr.useWorldSpace = true;
            _lr.loop = true;
            _lr.enabled = false; // 평소 숨김
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>지정 중심·반경으로 원을 그려 표시.</summary>
        public void ShowAt(Vector3 center, float radius)
        {
            if (_lr == null) return;
            _lr.loop = true;
            _lr.positionCount = segments;
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                _lr.SetPosition(i, center + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f));
            }
            _lr.enabled = true;
        }

        /// <summary>지정 중심에서 전후좌우로 length 만큼 뻗는 십자를 그려 표시.</summary>
        public void ShowCross(Vector3 center, float length)
        {
            if (_lr == null) return;

            // 원점↔끝 반복 패턴으로 4개 광선을 한 선에.
            Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right };
            _lr.loop = false;
            _lr.positionCount = dirs.Length * 2;
            for (int i = 0; i < dirs.Length; i++)
            {
                _lr.SetPosition(i * 2, center);
                _lr.SetPosition(i * 2 + 1, center + dirs[i] * length);
            }
            _lr.enabled = true;
        }

        /// <summary>원/십자를 숨김.</summary>
        public void Hide()
        {
            if (_lr != null) _lr.enabled = false;
        }
    }
}
