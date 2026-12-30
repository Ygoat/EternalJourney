namespace EternalJourney.Cores.Models.Save;

using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 保存しておくビルド（出撃の構成）の枠
/// </summary>
public static class BuildSlots
{
    /// <summary>
    /// 枠の数
    /// </summary>
    public const int COUNT = 10;

    /// <summary>
    /// 何も入っていない枠
    /// </summary>
    public static IReadOnlyList<Loadout?> Empty { get; } = new Loadout?[COUNT];

    /// <summary>
    /// 枠の数をそろえ、使えない構成を捨てる
    /// </summary>
    public static IReadOnlyList<Loadout?> Sanitize(IReadOnlyList<Loadout?>? builds) =>
        Enumerable.Range(0, COUNT)
            .Select(slot => builds is not null && slot < builds.Count && builds[slot]?.IsValid() == true ? builds[slot] : null)
            .ToArray();

    /// <summary>
    /// 1つの枠だけを入れ替える
    /// </summary>
    public static IReadOnlyList<Loadout?> With(this IReadOnlyList<Loadout?> builds, int slot, Loadout? build) =>
        builds.Select((current, i) => i == slot ? build : current).ToArray();

    /// <summary>
    /// 同じ中身のビルドが入っている枠の番号（なければ -1）
    /// </summary>
    public static int Find(this IReadOnlyList<Loadout?> builds, Loadout? build)
    {
        for (int slot = 0; build is not null && slot < builds.Count; slot++)
        {
            if (builds[slot]?.SameAs(build) == true)
            {
                return slot;
            }
        }
        return -1;
    }
}
