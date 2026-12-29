namespace EternalJourney.Cores.Models.Research;

/// <summary>
/// 研究カードのレアリティ（数値が大きいほど強力）
/// </summary>
public enum ResearchRarity
{
    Common = 0,
    Rare = 1,
    Epic = 2,
    Legendary = 3,

    /// <summary>
    /// 進化カード（抽選では出ず、同じ系統のカードを集めると出る）
    /// </summary>
    Evolution = 4,
}
