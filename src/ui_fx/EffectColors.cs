namespace EternalJourney.UiFx;

using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Ui;
using Godot;

/// <summary>
/// 効果の系統・印の色（アイコン・タグ・衝撃波で同じ色を使い、見ただけで何の効果か分かるようにする）
/// </summary>
public static class EffectColors
{
    /// <summary>
    /// 効果の系統の色
    /// </summary>
    public static Color Of(EffectTone tone) => tone switch
    {
        EffectTone.Attack => new Color(1f, 0.42f, 0.36f),
        EffectTone.Rapid => new Color(1f, 0.88f, 0.3f),
        EffectTone.Bullet => new Color(0.36f, 0.86f, 1f),
        EffectTone.Beam => new Color(1f, 0.5f, 0.85f),
        EffectTone.Blast => new Color(1f, 0.62f, 0.22f),
        EffectTone.Poison => new Color(0.76f, 0.5f, 1f),
        EffectTone.Freeze => new Color(0.72f, 0.95f, 1f),
        EffectTone.Spark => new Color(1f, 0.97f, 0.62f),
        EffectTone.Disrupt => new Color(0.74f, 0.95f, 0.3f),
        EffectTone.Guard => new Color(0.46f, 0.62f, 1f),
        EffectTone.Repair => new Color(0.36f, 1f, 0.56f),
        EffectTone.Supply => new Color(0.8f, 0.84f, 0.92f),
        _ => Colors.White,
    };

    /// <summary>
    /// 印の色（掛け合わせは、戦闘中に出る文字と同じ色）
    /// </summary>
    public static Color Of(MarkTone tone) => tone switch
    {
        MarkTone.Good => new Color(0.45f, 1f, 0.62f),
        MarkTone.Detonation => new Color(1f, 0.6f, 0.3f),
        MarkTone.Sustained => new Color(0.45f, 0.9f, 1f),
        MarkTone.Infection => new Color(0.55f, 1f, 0.5f),
        _ => Colors.White,
    };

    /// <summary>
    /// 状態異常の属性の色
    /// </summary>
    public static Color Of(StatusElement element) => element switch
    {
        StatusElement.Corrosion => new Color(0.76f, 0.5f, 1f),
        StatusElement.Burn => new Color(1f, 0.55f, 0.2f),
        StatusElement.Freeze => new Color(0.55f, 0.9f, 1f),
        StatusElement.Shock => new Color(1f, 0.93f, 0.35f),
        StatusElement.ArmorBreak => new Color(1f, 0.45f, 0.6f),
        StatusElement.Control => new Color(0.5f, 1f, 0.55f),
        _ => Colors.White,
    };

    /// <summary>
    /// 掛け合わせの色（起爆型は橙、継続型は青緑。伝染は掌握と同じ緑）
    /// </summary>
    public static Color Of(StatusReaction reaction) => Of(TileMark.ToneOf(reaction));

    /// <summary>
    /// 状態異常が掛かった機体に掛ける色（Lv1 は変えず、Lv3 で全身が染まる）
    /// </summary>
    public static Color TintOf(StatusElement element, int level) => level < 2
        ? Colors.White
        : Colors.White.Lerp(Of(element) * 1.35f, level == 2 ? 0.35f : 0.85f) with { A = 1f };

    /// <summary>
    /// 色を変えるボタンの状態
    /// </summary>
    private static readonly string[] States = { "normal", "hover", "pressed", "hover_pressed", "focus" };

    /// <summary>
    /// ボタンのアイコンに色を付ける（None なら元の色のまま）
    /// </summary>
    public static void Tint(Button button, EffectTone tone)
    {
        if (tone == EffectTone.None)
        {
            return;
        }
        foreach (string state in States)
        {
            button.AddThemeColorOverride($"icon_{state}_color", Of(tone));
        }
    }
}
