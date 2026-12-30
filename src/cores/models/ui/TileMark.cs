namespace EternalJourney.Cores.Models.Ui;

using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Status;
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

    /// <summary>積んだ武器と、起爆型の掛け合わせ（熱衝撃・爆燃など）を起こす</summary>
    Detonation,

    /// <summary>積んだ武器と、継続型の掛け合わせ（電解・漏電など）を起こす</summary>
    Sustained,

    /// <summary>積んだ武器と「伝染」を起こす</summary>
    Infection,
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
    /// 掛け合わせの印の種類
    /// </summary>
    public static MarkTone ToneOf(StatusReaction reaction) =>
        StatusReactions.Get(reaction).Detonates ? MarkTone.Detonation : MarkTone.Sustained;

    /// <summary>
    /// この数までなら、掛け合わせの札に短い説明を添える（多いと1行に収まらない）
    /// </summary>
    private const int DESCRIBED_TAGS = 2;

    /// <summary>
    /// 積んだ武器で起こせる掛け合わせの札（1つもなければ、組み方の案内を出す）
    /// </summary>
    public static IReadOnlyList<TileMark> ReactionTags(IReadOnlyList<WeaponType> weapons)
    {
        var tags = WeaponReactions.Formed(weapons)
            .Select(def => (Tone: ToneOf(def.Reaction), def.Name, def.Effect)).ToList();
        if (WeaponReactions.Infects(weapons))
        {
            tags.Add((MarkTone.Infection, WeaponReactions.INFECTION, WeaponReactions.INFECTION_EFFECT));
        }
        if (tags.Count == 0)
        {
            return new[] { new TileMark(MarkTone.None, "違う属性の武器を並べると、掛け合わせが起きる") };
        }
        bool described = tags.Count <= DESCRIBED_TAGS;
        return tags.Select(tag => new TileMark(tag.Tone, described ? $"{tag.Name} {tag.Effect}" : tag.Name)).ToArray();
    }

    /// <summary>
    /// 積んだ武器と掛け合わせを起こす武器の印（なければ付けない）
    /// </summary>
    public static TileMark OfPartner(IReadOnlyList<WeaponType> mounted, WeaponDefinition weapon)
    {
        if (WeaponReactions.PartnerOf(mounted, weapon) is StatusReactionDefinition reaction)
        {
            return new TileMark(ToneOf(reaction.Reaction), reaction.Name);
        }
        return WeaponReactions.InfectsWith(mounted, weapon) ? new TileMark(MarkTone.Infection, WeaponReactions.INFECTION) : default;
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
