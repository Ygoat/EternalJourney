namespace EternalJourney.Cores.Models.Status;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 武器の組み合わせで起こせる、状態異常の掛け合わせ（選択画面・図鑑の表示に使う）
/// </summary>
public static class WeaponReactions
{
    /// <summary>
    /// 掌握とほかの属性の組で起きる効果の名前
    /// </summary>
    public const string INFECTION = "伝染";

    /// <summary>
    /// 伝染のくわしい説明
    /// </summary>
    public const string INFECTION_DETAIL = "混乱した敵の弾がほかの敵に当たると、持っている状態異常がうつる。混乱した敵を倒したときも、まわりの敵へうつる。ボスは混乱しない。";

    /// <summary>
    /// 積んだ武器の属性（同じものは1つにまとめる）
    /// </summary>
    public static IReadOnlyList<StatusElement> ElementsOf(IReadOnlyList<WeaponType> weapons) =>
        weapons.Select(type => WeaponCatalog.Get(type).Element).OfType<StatusElement>().Distinct().ToArray();

    /// <summary>
    /// 積んだ武器で起こせる反応（起爆型が先）
    /// </summary>
    public static IReadOnlyList<StatusReactionDefinition> Formed(IReadOnlyList<WeaponType> weapons)
    {
        IReadOnlyList<StatusElement> elements = ElementsOf(weapons);
        return StatusReactions.All.Where(def => elements.Contains(def.First) && elements.Contains(def.Second)).ToArray();
    }

    /// <summary>
    /// 掌握の武器で、ほかの武器の状態異常を伝染させられるか
    /// </summary>
    public static bool Infects(IReadOnlyList<WeaponType> weapons)
    {
        IReadOnlyList<StatusElement> elements = ElementsOf(weapons);
        return elements.Count > 1 && elements.Contains(StatusElement.Control);
    }

    /// <summary>
    /// 積んだ武器とこれから積む武器で起きる反応（いくつもあれば起爆型を先に選ぶ。なければ null）
    /// </summary>
    public static StatusReactionDefinition? PartnerOf(IReadOnlyList<WeaponType> mounted, WeaponDefinition candidate) =>
        candidate.Element is not StatusElement element
            ? null
            : ElementsOf(mounted).Select(other => StatusReactions.Between(element, other)).OfType<StatusReactionDefinition>()
                .OrderByDescending(def => def.Detonates).FirstOrDefault();

    /// <summary>
    /// 積んだ武器とこれから積む武器で、伝染が起きるか
    /// </summary>
    public static bool InfectsWith(IReadOnlyList<WeaponType> mounted, WeaponDefinition candidate) =>
        candidate.Element is StatusElement element
            && ElementsOf(mounted).Any(other => other != element && (other == StatusElement.Control || element == StatusElement.Control));

    /// <summary>
    /// 武器の属性と、掛け合わせの相手の説明（属性のない武器は空）
    /// </summary>
    public static string PartnerText(WeaponType type)
    {
        if (WeaponCatalog.Get(type).Element is not StatusElement element)
        {
            return "";
        }
        string head = $"属性: {StatusElements.NameOf(element)}";
        if (element == StatusElement.Control)
        {
            return $"{head}\n掛け合わせ: ほかの属性すべてと「{INFECTION}」";
        }
        IEnumerable<string> pairs = StatusReactions.All.Where(def => def.Has(element))
            .Select(def => $"{StatusElements.NameOf(def.PartnerOf(element))}で{def.Name}");
        return $"{head}\n掛け合わせ: {string.Join("・", pairs)}";
    }
}
