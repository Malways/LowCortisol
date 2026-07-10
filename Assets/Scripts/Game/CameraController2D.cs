using UnityEngine;

namespace Game
{
    /// <summary>
    /// RTS 스타일 2D 카메라. 화살표 키 또는 화면 모서리로 커서를 가져가면 그 방향으로 이동한다.
    /// 보이는 영역이 worldBounds 를 벗어나지 않도록 클램프한다. (Orthographic 카메라 기준)
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraController2D : MonoBehaviour
    {
        [Header("이동")]
        [Tooltip("화살표 키 이동 속도 (월드 유닛/초).")]
        [SerializeField] private float keyMoveSpeed = 10f;

        [Tooltip("화면 모서리 엣지 스크롤 속도 (월드 유닛/초).")]
        [SerializeField] private float edgeScrollSpeed = 10f;

        [Header("엣지 스크롤")]
        [Tooltip("엣지 스크롤 사용 여부.")]
        [SerializeField] private bool enableEdgeScroll = true;

        [Tooltip("화면 가장자리에서 이 픽셀 이내에 커서가 있으면 그 방향으로 이동.")]
        [SerializeField] private float edgeThreshold = 80f;

        [Header("경계 (보이는 영역이 이 사각형을 벗어나지 않음)")]
        [Tooltip("카메라가 보여줄 수 있는 월드 좌표 한계. (x,y = 좌하단 / width,height = 크기)")]
        [SerializeField] private Rect worldBounds = new Rect(-20f, -20f, 40f, 40f);

        [Tooltip("경계 클램프 사용 여부.")]
        [SerializeField] private bool clampToBounds = true;

        private Camera _cam;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        private void Update()
        {
            Vector2 keyDir = ReadKeyInput();
            Vector2 edgeDir = ReadEdgeInput();

            // 대각선이 더 빨라지지 않도록 각 소스별로 정규화 후, 각자 속도를 적용.
            if (keyDir.sqrMagnitude > 1f) keyDir.Normalize();
            if (edgeDir.sqrMagnitude > 1f) edgeDir.Normalize();

            Vector2 move = keyDir * keyMoveSpeed + edgeDir * edgeScrollSpeed;
            transform.position += (Vector3)(move * Time.unscaledDeltaTime);

            if (clampToBounds)
                ClampToBounds();
        }

        /// <summary>화살표 키 또는 WASD 입력 방향.</summary>
        private static Vector2 ReadKeyInput()
        {
            Vector2 dir = Vector2.zero;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) dir.x -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) dir.x += 1f;
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) dir.y += 1f;
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) dir.y -= 1f;
            return dir;
        }

        /// <summary>커서가 화면 모서리에 있으면 그 방향.</summary>
        private Vector2 ReadEdgeInput()
        {
            if (!enableEdgeScroll) return Vector2.zero;

            Vector3 m = Input.mousePosition;

            // 창 밖으로 나간 커서는 무시.
            if (m.x < 0f || m.x > Screen.width || m.y < 0f || m.y > Screen.height)
                return Vector2.zero;

            Vector2 dir = Vector2.zero;
            if (m.x <= edgeThreshold) dir.x -= 1f;
            if (m.x >= Screen.width - edgeThreshold) dir.x += 1f;
            if (m.y <= edgeThreshold) dir.y -= 1f;
            if (m.y >= Screen.height - edgeThreshold) dir.y += 1f;
            return dir;
        }

        /// <summary>보이는 영역(ortho 크기+가로세로비)이 worldBounds 안에 들어오도록 위치 보정.</summary>
        private void ClampToBounds()
        {
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;

            float minX = worldBounds.xMin + halfW;
            float maxX = worldBounds.xMax - halfW;
            float minY = worldBounds.yMin + halfH;
            float maxY = worldBounds.yMax - halfH;

            Vector3 p = transform.position;
            // 경계가 뷰보다 작으면 중앙에 고정.
            p.x = minX <= maxX ? Mathf.Clamp(p.x, minX, maxX) : worldBounds.center.x;
            p.y = minY <= maxY ? Mathf.Clamp(p.y, minY, maxY) : worldBounds.center.y;
            transform.position = p;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Vector3 c = new Vector3(worldBounds.center.x, worldBounds.center.y, 0f);
            Gizmos.DrawWireCube(c, new Vector3(worldBounds.width, worldBounds.height, 0f));
        }
    }
}
