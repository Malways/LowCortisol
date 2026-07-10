namespace Game
{
    /// <summary>타워 툴팁 문구 포맷 헬퍼. 모든 타워가 공통 액션 안내 줄을 붙인다.</summary>
    public static class TowerTooltip
    {
        /// <summary>업그레이드 최대 레벨. 이 값에 도달하면 더는 업그레이드 불가.</summary>
        public const int MaxUpgradeLevel = 3;

        /// <summary>기본 판매액, 업그레이드 1회당 추가 판매액.</summary>
        public const int BaseSellValue = 50;
        public const int SellBonusPerUpgrade = 50;

        /// <summary>다음 업그레이드 비용 = (현재 레벨 + 1) × 100.</summary>
        public static int UpgradeCost(int upgradeLevel) => (upgradeLevel + 1) * 100;

        /// <summary>판매액 = 기본 50 + 레벨 × 50 (업그레이드마다 +50).</summary>
        public static int SellValue(int upgradeLevel) => BaseSellValue + upgradeLevel * SellBonusPerUpgrade;

        /// <summary>이름 + (설명) + 빈 줄 + 현재 업그레이드 레벨 + 액션 안내(실제 업그레이드 비용·판매액 포함).
        /// 최대 레벨이면 "업그레이드 불가"를 표기하고 좌클릭 안내를 뺀다.</summary>
        public static string Format(string towerName, string description, int upgradeLevel)
        {
            string head = string.IsNullOrEmpty(description) ? towerName : $"{towerName}\n{description}";
            bool maxed = upgradeLevel >= MaxUpgradeLevel;
            int sell = SellValue(upgradeLevel);
            string levelLine = maxed
                ? $"현재 업그레이드 레벨 : {upgradeLevel} (업그레이드 불가)"
                : $"현재 업그레이드 레벨 : {upgradeLevel}";
            string action = maxed
                ? $"(우클릭으로 {sell}G에 판매)"
                : $"(좌클릭으로 {UpgradeCost(upgradeLevel)}G 업그레이드, 우클릭으로 {sell}G에 판매)";
            return $"{head}\n\n{levelLine}\n{action}";
        }
    }
}
