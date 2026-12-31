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
/// 印の文字を出す所
/// </summary>
public enum MarkPlace
{
    /// <summary>色の枠と、左上の札</summary>
    Badge,

    /// <summary>右上の黄色い文字だけ（枠は付けない）</summary>
    Corner,
}

/// <summary>
/// タイルや一覧に付ける印
/// </summary>
/// <param name="Tone">種類（枠と文字の色を決める）</param>
/// <param name="Text">短い文字（空なら出さない）</param>
/// <param name="Place">文字を出す所</param>
public readonly record struct TileMark(MarkTone Tone, string Text = "", MarkPlace Place = MarkPlace.Badge)
{
    /// <summary>
    /// 掛け合わせが起きる武器の印
    /// </summary>
    public const string STAR = "★";

    /// <summary>
    /// 何かを目立たせる印か（暗くするだけの印は含まない）
    /// </summary>
    public bool Stands => Tone is not (MarkTone.None or MarkTone.Weak);

    /// <summary>
    /// 掛け合わせの印の種類
    /// </summary>
    public static MarkTone ToneOf(StatusReaction reaction) =>
        StatusReactions.Get(reaction).Detonates ? MarkTone.Detonation : MarkTone.Sustained;

    /// <summary>
    /// 積んだ武器と掛け合わせを起こす武器の印（なければ付けない）
    /// </summary>
    /// <param name="mounted">積んだ武器</param>
    /// <param name="weapon">印を付ける武器</param>
    public static TileMark OfPartner(IReadOnlyList<WeaponType> mounted, WeaponDefinition weapon)
    {
        MarkTone tone = WeaponReactions.PartnerOf(mounted, weapon) is StatusReactionDefinition reaction
            ? ToneOf(reaction.Reaction)
            : WeaponReactions.InfectsWith(mounted, weapon) ? MarkTone.Infection : MarkTone.None;
        return tone == MarkTone.None ? default : new TileMark(tone, STAR, MarkPlace.Corner);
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
