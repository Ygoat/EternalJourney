namespace EternalJourney.Cores.Models.Ui;

using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 積んだ武器で起こせる掛け合わせの札
/// </summary>
/// <param name="Tone">印の種類（札の色を決める）</param>
/// <param name="Name">掛け合わせの名前</param>
/// <param name="Detail">マウスを乗せたときに出す説明</param>
public sealed record SynergyTag(MarkTone Tone, string Name, InfoEntry Detail)
{
    private const string CAPTION = "掛け合わせ";

    /// <summary>
    /// 札が1つもないときに出す、起こし方の案内
    /// </summary>
    public const string HINT = "異なる状態異常の武器2つ以上で相乗効果が発生";

    /// <summary>
    /// 積んだ武器で起こせる掛け合わせの札（起爆型・継続型・伝染の順。なければ空）
    /// </summary>
    public static IReadOnlyList<SynergyTag> ListOf(IReadOnlyList<WeaponType> weapons)
    {
        IEnumerable<SynergyTag> tags = WeaponReactions.Formed(weapons).Select(Of);
        return (WeaponReactions.Infects(weapons) ? tags.Append(Infection) : tags).ToArray();
    }

    /// <summary>
    /// 反応の札
    /// </summary>
    public static SynergyTag Of(StatusReactionDefinition def)
    {
        // 起爆型は両方が Lv3、継続型は両方が Lv2 で起きる
        string level = def.Detonates ? "Lv3" : "Lv2";
        return new SynergyTag(TileMark.ToneOf(def.Reaction), def.Name, new InfoEntry(
            CAPTION, def.Name, def.Detonates ? "起爆型" : "継続型", def.Detail,
            new[] { new InfoStat("条件", $"{StatusElements.NameOf(def.First)} {level} ＋ {StatusElements.NameOf(def.Second)} {level}") }));
    }

    /// <summary>
    /// 伝染の札
    /// </summary>
    private static SynergyTag Infection { get; } = new(MarkTone.Infection, WeaponReactions.INFECTION, new InfoEntry(
        CAPTION, WeaponReactions.INFECTION, "伝染型", WeaponReactions.INFECTION_DETAIL,
        new[] { new InfoStat("条件", $"{StatusElements.NameOf(StatusElement.Control)} Lv3 ＋ ほかの状態異常") }));
}
