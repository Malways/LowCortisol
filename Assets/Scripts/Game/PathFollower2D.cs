using UnityEngine;

namespace Game
{
    /// <summary>
    /// 웨이포인트 배열을 따라갈 "현재 목표 지점"을 관리한다.
    /// 위치를 직접 옮기지 않는다 — 방향만 제공하고, 실제 이동은 EnemySteering2D가 힘으로 처리한다.
    /// </summary>
    public class PathFollower2D : MonoBehaviour
    {
        [Tooltip("따라갈 경로. 순서대로 이동한다.")]
        [SerializeField] private Transform[] waypoints;

        [Tooltip("이 거리 안에 들어오면 다음 웨이포인트로 넘어간다.")]
        [SerializeField] private float arriveRadius = 0.4f;

        [Tooltip("마지막 웨이포인트 도착 후 반복할지 여부.")]
        [SerializeField] private bool loop = false;

        [Header("디버그")]
        [Tooltip("현재 목표 지점까지 선을 그린다. (Game 뷰에서 보려면 상단 Gizmos 토글 ON)")]
        [SerializeField] private bool drawTargetLine = true;
        [SerializeField] private Color targetLineColor = Color.cyan;

        private int _index;
        private int _dir = 1;  // +1 = 정방향, -1 = 역행

        /// <summary>경로의 마지막 웨이포인트에 도달했는지 (정방향 끝).</summary>
        public bool ReachedEnd { get; private set; }

        /// <summary>역행하여 시작 지점(WP0)으로 되돌아왔는지.</summary>
        public bool ReachedStart { get; private set; }

        /// <summary>
        /// 경로 진행도. 값이 클수록 경로를 더 많이 나아간(앞선) 적이다.
        /// = 직전 웨이포인트 인덱스 + 현재 구간에서 목표에 가까워진 비율.
        /// </summary>
        public float PathProgress
        {
            get
            {
                if (waypoints == null || waypoints.Length == 0) return 0f;

                int prevIdx = _index - _dir; // 진행 방향의 직전 웨이포인트
                if (prevIdx < 0 || prevIdx >= waypoints.Length ||
                    waypoints[prevIdx] == null || waypoints[_index] == null)
                    return _index; // 구간 정보 없으면 인덱스만

                Vector2 prev = waypoints[prevIdx].position;
                Vector2 target = TargetPoint;
                Vector2 pos = transform.position;

                float seg = Vector2.Distance(prev, target);
                float frac = seg > 0.001f ? 1f - Mathf.Clamp01(Vector2.Distance(pos, target) / seg) : 1f;

                // prevIdx 에서 _index 쪽으로 frac 만큼 진행. (역행이면 자연히 감소)
                return prevIdx + frac * (_index - prevIdx);
            }
        }

        /// <summary>현재 향하고 있는 목표 지점.</summary>
        public Vector2 TargetPoint =>
            (waypoints != null && _index >= 0 && _index < waypoints.Length)
                ? (Vector2)waypoints[_index].position
                : (Vector2)transform.position;

        public void SetPath(Transform[] path)
        {
            waypoints = path;
            _index = 0;
            _dir = 1;
            ReachedEnd = false;
            ReachedStart = false;
        }

        /// <summary>진행 방향을 역행으로 뒤집는다. 현재 목표의 이전 웨이포인트를 새 목표로 잡는다.</summary>
        public void Reverse()
        {
            _dir = -1;
            ReachedEnd = false;
            ReachedStart = false;
            _index = Mathf.Max(0, _index - 1);
        }

        /// <summary>현재 위치에서 가장 가까운 웨이포인트를 목표로 잡는다. (유인/스턴 후 경로 복귀)</summary>
        public void SnapToNearestWaypoint()
        {
            if (waypoints == null || waypoints.Length == 0) return;

            Vector2 pos = transform.position;
            int nearest = _index;
            float minSqr = float.MaxValue;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                float d = ((Vector2)waypoints[i].position - pos).sqrMagnitude;
                if (d < minSqr) { minSqr = d; nearest = i; }
            }

            _index = nearest;
            ReachedEnd = false;
            ReachedStart = false;
        }

        private void Update()
        {
            if (ReachedEnd || ReachedStart || waypoints == null || waypoints.Length == 0)
                return;

            // 현재 목표 지점까지 선을 그린다 (디버깅용).
            if (drawTargetLine)
                Debug.DrawLine(transform.position, TargetPoint, targetLineColor);

            // 목표에 충분히 가까워지면 다음 웨이포인트로.
            Vector2 toTarget = TargetPoint - (Vector2)transform.position;
            if (toTarget.sqrMagnitude <= arriveRadius * arriveRadius)
                Advance();
        }

        /// <summary>진행 방향으로 목표를 한 칸 옮긴다.</summary>
        private void Advance()
        {
            _index += _dir;

            if (_dir > 0 && _index >= waypoints.Length)
            {
                if (loop) _index = 0;
                else { _index = waypoints.Length - 1; ReachedEnd = true; }
            }
            else if (_dir < 0 && _index < 0)
            {
                _index = 0;
                ReachedStart = true;
            }
        }

        /// <summary>현재 목표를 향하는 단위 방향 벡터. 경로 끝/시작에 도달했으면 0.</summary>
        public Vector2 DirectionToTarget()
        {
            if (ReachedEnd || ReachedStart) return Vector2.zero;
            Vector2 toTarget = TargetPoint - (Vector2)transform.position;
            return toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.zero;
        }

        private void OnDrawGizmosSelected()
        {
            if (waypoints == null) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawWireSphere(waypoints[i].position, arriveRadius);
                if (i + 1 < waypoints.Length && waypoints[i + 1] != null)
                    Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
            }
        }
    }
}
