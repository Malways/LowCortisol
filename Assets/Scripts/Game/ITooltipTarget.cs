namespace Game
{
    /// <summary>
    /// 마우스 호버 시 툴팁에 표시할 정보를 제공하는 대상. (적, 타워 등)
    /// Tooltip 이 GetComponentInParent 로 찾아 GetTooltipText() 를 표시한다.
    /// </summary>
    public interface ITooltipTarget
    {
        string GetTooltipText();
    }
}
