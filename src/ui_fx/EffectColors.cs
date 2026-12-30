namespace EternalJourney.UiFx;

using EternalJourney.Cores.Models.Skill;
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
    /// 印の色（粉砕・過熱・誘爆は、戦闘中に出る文字と同じ色）
    /// </summary>
    public static Color Of(MarkTone tone) => tone switch
    {
        MarkTone.Good => new Color(0.45f, 1f, 0.62f),
        MarkTone.Shatter => new Color(0.55f, 0.95f, 1f),
        MarkTone.Overheat => new Color(1f, 0.45f, 0.35f),
        MarkTone.Ignite => new Color(0.95f, 0.55f, 1f),
        _ => Colors.White,
    };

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
