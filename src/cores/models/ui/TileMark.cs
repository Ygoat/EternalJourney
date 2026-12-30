namespace EternalJourney.Cores.Models.Ui;

using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// タイルに付ける印の種類
/// </summary>
public enum MarkTone
{
    /// <summary>印なし</summary>
    None,

    /// <summary>積んだ武器とよく合う</summary>
    Good,

    /// <summary>積んだ武器には効かない（暗くする）</summary>
    Weak,

    /// <summary>積んだ武器と「粉砕」を起こす</summary>
    Shatter,

    /// <summary>積んだ武器と「過熱」を起こす</summary>
    Overheat,

    /// <summary>「誘爆」を起こす</summary>
    Ignite,
}

/// <summary>
/// タイルや一覧に付ける印
/// </summary>
/// <param name="Tone">種類（枠と文字の色を決める）</param>
/// <param name="Text">短い文字（空なら出さない）</param>
public readonly record struct TileMark(MarkTone Tone, string Text = "")
{
    /// <summary>
    /// 目立たせる印か
    /// </summary>
    public bool Stands => Tone is not (MarkTone.None or MarkTone.Weak);

    /// <summary>
    /// 相乗効果の印の種類
    /// </summary>
    public static MarkTone ToneOf(SynergyType type) => type switch
    {
        SynergyType.Shatter => MarkTone.Shatter,
        SynergyType.Overheat => MarkTone.Overheat,
        _ => MarkTone.Ignite,
    };

    /// <summary>
    /// 積んだ武器で成立した相乗効果の札（粉砕も過熱もなければ、組み方の案内を添える）
    /// </summary>
    public static IReadOnlyList<TileMark> SynergyTags(IReadOnlyList<WeaponType> weapons)
    {
        IReadOnlyList<SynergyType> formed = WeaponSynergy.Formed(weapons);
        var tags = formed.Select(type => new TileMark(ToneOf(type), WeaponSynergy.TagText(type))).ToList();
        if (!formed.Any(type => type is SynergyType.Shatter or SynergyType.Overheat))
        {
            tags.Add(new TileMark(MarkTone.None, "止める＋爆発 / 毒＋レーザーで相乗効果"));
        }
        return tags;
    }

    /// <summary>
    /// 積んでいる武器との相性の印
    /// </summary>
    public static TileMark Of(Fit fit) => fit switch
    {
        Fit.Good => new TileMark(MarkTone.Good, "合う"),
        Fit.Weak => new TileMark(MarkTone.Weak),
        _ => default,
    };
}
