namespace EternalJourney.ResearchUI;

using EternalJourney.Cores.Models.Research;
using Godot;

/// <summary>
/// 研究カードの表示スタイル（色・表記）
/// </summary>
public static class ResearchCardStyle
{
    /// <summary>
    /// レアリティの色
    /// </summary>
    public static Color RarityColor(ResearchRarity rarity) => rarity switch
    {
        ResearchRarity.Common => new Color(0.85f, 0.85f, 0.85f),
        ResearchRarity.Rare => new Color(0.35f, 0.65f, 1f),
        ResearchRarity.Epic => new Color(0.75f, 0.4f, 1f),
        ResearchRarity.Legendary => new Color(1f, 0.75f, 0.2f),
        ResearchRarity.Evolution => new Color(0.3f, 1f, 0.7f),
        _ => Colors.White,
    };

    /// <summary>
    /// 枠の絵。レアリティが高いほど角の飾りが増える
    /// </summary>
    public static string FramePath(ResearchRarity rarity) => rarity switch
    {
        ResearchRarity.Evolution or ResearchRarity.Legendary => "res://assets/pixel/ui/card_2.png",
        ResearchRarity.Epic or ResearchRarity.Rare => "res://assets/pixel/ui/card_1.png",
        _ => "res://assets/pixel/ui/card_0.png",
    };
}
