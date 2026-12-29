namespace EternalJourney.ResearchUI;

using EternalJourney.Cores.Models.Research;
using Godot;

/// <summary>
/// 研究カードの輝き方（レアリティごと）
/// </summary>
/// <param name="Light">カードを照らす、動く光の強さ</param>
/// <param name="Sheen">斜めに走る照り返しの強さ</param>
/// <param name="SheenPeriod">照り返しが走る間隔（秒）</param>
/// <param name="Window">窓の中の光の強さ</param>
/// <param name="Aura">後光の明るさ</param>
/// <param name="Reach">後光が届く幅（ドット）</param>
/// <param name="Beat">後光の脈動の深さ</param>
/// <param name="Flame">後光が炎のようにゆらめく割合</param>
/// <param name="Rays">回る光線の強さ</param>
/// <param name="Runners">縁を走る光の数</param>
/// <param name="Rainbow">虹色にする割合</param>
/// <param name="Sparkles">まわりを舞うきらめきの数</param>
public readonly record struct CardShine(
    float Light, float Sheen, float SheenPeriod, float Window, float Aura, float Reach,
    float Beat, float Flame, float Rays, int Runners, float Rainbow, int Sparkles);

/// <summary>
/// 研究カードの表示スタイル（色・絵・輝き）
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
    /// レアリティごとの輝き。静かな銀 → 青い光 → 紫の炎 → 金の光線 → 虹色、と段階的に派手にする
    /// </summary>
    public static CardShine Shine(ResearchRarity rarity) => rarity switch
    {
        ResearchRarity.Rare => new CardShine(0.8f, 0.55f, 4.5f, 0.5f, 0.8f, 14f, 0.5f, 0f, 0f, 0, 0f, 8),
        ResearchRarity.Epic => new CardShine(1f, 0.8f, 3.2f, 0.75f, 1f, 24f, 0.6f, 0.8f, 0f, 1, 0f, 16),
        ResearchRarity.Legendary => new CardShine(1.2f, 1.1f, 2.2f, 1f, 1.2f, 28f, 0.6f, 0.5f, 1f, 1, 0f, 30),
        ResearchRarity.Evolution => new CardShine(1.2f, 1.2f, 1.8f, 1.1f, 1.15f, 28f, 0.6f, 0.4f, 0.6f, 2, 1f, 30),
        _ => new CardShine(0.55f, 0f, 6f, 0.25f, 0.3f, 5f, 0f, 0f, 0f, 0, 0f, 0),
    };

    /// <summary>
    /// カード本体の絵（色と法線）。レアリティが高いほど飾りが増える
    /// </summary>
    public static string BodyPath(ResearchRarity rarity) => $"res://assets/pixel/{BodyName(rarity)}.tres";

    /// <summary>
    /// カード本体の発光部分の絵
    /// </summary>
    public static string BodyGlowPath(ResearchRarity rarity) => $"res://assets/pixel/{BodyName(rarity)}_g.png";

    /// <summary>
    /// 窓に浮かべる紋章の絵（色と法線）
    /// </summary>
    public static string EmblemPath(ResearchTarget target) => $"res://assets/pixel/{EmblemName(target)}.tres";

    /// <summary>
    /// 紋章の発光部分の絵
    /// </summary>
    public static string EmblemGlowPath(ResearchTarget target) => $"res://assets/pixel/{EmblemName(target)}_g.png";

    private static string BodyName(ResearchRarity rarity) => rarity switch
    {
        ResearchRarity.Rare => "card_rare",
        ResearchRarity.Epic => "card_epic",
        ResearchRarity.Legendary => "card_legendary",
        ResearchRarity.Evolution => "card_evolution",
        _ => "card_common",
    };

    private static string EmblemName(ResearchTarget target) => target switch
    {
        ResearchTarget.Weapon => "emblem_weapon",
        ResearchTarget.Skill => "emblem_skill",
        ResearchTarget.SP => "emblem_sp",
        _ => "emblem_ship",
    };
}
