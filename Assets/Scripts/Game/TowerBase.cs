using UnityEngine;

namespace Game
{
    /// <summary>
    /// 타워 배치 슬롯. 툴팁으로 안내한다. 좌클릭 감지는 TowerPurchaseMaster 가 OverlapPoint 로 처리하며,
    /// 슬롯이 클릭되면 구매창이 이 슬롯을 대상으로 열린다. (OnMouseDown 은 UI 가 가리면 안 먹어서 안 씀)
    /// 구매가 완료되면 이 슬롯은 삭제되고 그 자리에 타워가 생성된다.
    /// 툴팁 호버·클릭 감지를 위해 Tower 레이어 + Collider2D 필요.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TowerBase : MonoBehaviour, ITooltipTarget
    {
        [Tooltip("포인팅 시 툴팁 문구.")]
        [SerializeField] private string prompt = "이곳을 좌클릭해 직원을 배치하세요";

        public string GetTooltipText() => prompt;
    }
}
