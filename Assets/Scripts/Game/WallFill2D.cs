using UnityEngine;

namespace Game
{
    /// <summary>
    /// 자신의 Collider2D 모양대로 메시를 만들어 단색으로 꽉 채워 표시한다. (벽 시각화)
    /// Box·Polygon·Circle·Capsule 등 어떤 Collider2D 든 그 형태로 채워진다.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class WallFill2D : MonoBehaviour
    {
        [Tooltip("채울 색 (알파로 반투명도 조절).")]
        [SerializeField] private Color color = new Color(0.25f, 0.25f, 0.3f, 1f);

        [Tooltip("정렬 레이어.")]
        [SerializeField] private string sortingLayer = "Default";

        [Tooltip("같은 레이어 내 순서 (클수록 앞).")]
        [SerializeField] private int orderInLayer = 0;

        // 벽마다 머티리얼을 새로 만들지 않도록 하나를 공유하고, 색은 MaterialPropertyBlock 으로.
        private static Material _sharedMaterial;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private GameObject _holder;

        private void Start()
        {
            Collider2D col = GetComponent<Collider2D>();

            // CreateMesh 는 월드 좌표 메시를 준다. 따라서 렌더 오브젝트는 월드 원점(identity)이어야
            // 콜라이더와 정확히 겹친다. 벽 Transform 위에 그리면 위치가 이중으로 밀린다.
            Mesh mesh = col.CreateMesh(true, true);
            if (mesh == null) return;

            _holder = new GameObject($"{name}_WallFill");
            _holder.transform.position = Vector3.zero;
            _holder.transform.rotation = Quaternion.identity;
            _holder.transform.localScale = Vector3.one;
            _holder.transform.SetParent(transform, worldPositionStays: true); // 월드 identity 유지한 채 자식으로

            var mf = _holder.AddComponent<MeshFilter>();
            mf.mesh = mesh;

            var mr = _holder.AddComponent<MeshRenderer>();
            mr.sharedMaterial = GetSharedMaterial();
            mr.sortingLayerName = sortingLayer;
            mr.sortingOrder = orderInLayer;

            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(ColorId, color);
            mr.SetPropertyBlock(mpb);
        }

        private void OnDestroy()
        {
            if (_holder != null) Destroy(_holder);
        }

        private static Material GetSharedMaterial()
        {
            if (_sharedMaterial == null)
                _sharedMaterial = new Material(Shader.Find("Sprites/Default")); // 정점색·알파 지원
            return _sharedMaterial;
        }
    }
}
