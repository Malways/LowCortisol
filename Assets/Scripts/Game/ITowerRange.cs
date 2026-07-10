using UnityEngine;

namespace Game
{
    /// <summary>호버 시 사거리 원을 그릴 수 있는 대상(타워 등). 공유 RangeIndicator2D 가 참조한다.</summary>
    public interface ITowerRange
    {
        float Range { get; }
        Vector3 Center { get; }
    }

    /// <summary>사거리를 원 대신 전후좌우 십자로 표시하는 대상.</summary>
    public interface ICrossRange : ITowerRange { }

    /// <summary>우클릭으로 판매할 수 있는 배치된 타워. (TowerBase 슬롯은 제외)
    /// 판매 시 그 자리에 TowerBase 가 복원되고 SellValue 만큼 환급되며, 타워와 그 자식(풀 오브젝트 전체)이 제거된다.</summary>
    public interface ISellableTower
    {
        int SellValue { get; } // 판매 시 돌려받는 골드 (업그레이드마다 +50)
    }

    /// <summary>좌클릭으로 업그레이드할 수 있는 배치된 타워.
    /// 마스터가 CanUpgrade·NextUpgradeCost 로 판단·결제한 뒤 DoUpgrade 를 호출한다.</summary>
    public interface IUpgradableTower
    {
        bool CanUpgrade { get; }       // 최대 레벨 미만인가
        int NextUpgradeCost { get; }   // 다음 업그레이드 비용(G)
        void DoUpgrade();              // 결제 완료 후 실제 업그레이드
    }

    /// <summary>타워 종류.</summary>
    public enum TowerKind { Normal, Speaker, Lure, Humid, PaperPlane, SendHelp, Chatty, Money }

    /// <summary>점심 상점에서 Day 비례로 강화 가능한 타워. (필드에 있는 타워만 대상)
    /// 효과가 여러 개면 각각 별도 옵션으로 나뉜다 (variant 0..LunchBuffCount-1).</summary>
    public interface ILunchBuffable
    {
        TowerKind Kind { get; }
        int LunchBuffCount { get; }               // 제공하는 버프 옵션 수 (1 또는 2)
        void ApplyLunchUpgrade(int variant, int day); // variant 번째 버프만 적용
    }
}
