namespace EternalJourney.Cores.Models.Progress;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Save;

/// <summary>
/// クイック強化で伸びる項目1つ
/// </summary>
/// <param name="Item">項目</param>
/// <param name="Before">強化前のレベル</param>
/// <param name="After">強化後のレベル</param>
public sealed record UpgradeStep(ProgressItem Item, int Before, int After)
{
    /// <summary>
    /// 効果の変化（例: 威力 +6% → +12%）
    /// </summary>
    public string EffectText
    {
        get
        {
            string before = Item.Upgrade!.Effect(Before);
            string after = Item.Upgrade.Effect(After);
            // 「効果の名前 数値」の形なので、変化の後は数値だけを書く
            return $"{before} → {after[(after.LastIndexOf(' ') + 1)..]}";
        }
    }
}

/// <summary>
/// クイック強化の内容
/// </summary>
/// <param name="After">強化した後の進み具合</param>
/// <param name="Cost">使うコア</param>
/// <param name="Steps">伸びる項目（1つも強化できなければ空）</param>
public sealed record QuickUpgradePlan(ProgressData After, long Cost, IReadOnlyList<UpgradeStep> Steps)
{
    /// <summary>
    /// 強化できるものがあるか
    /// </summary>
    public bool HasSteps => Steps.Count > 0;
}

/// <summary>
/// 今装備しているものを、まとめてまんべんなく強化する
/// </summary>
public static class QuickUpgrade
{
    /// <summary>
    /// 強化の対象（積んでいる武器・乗っているクルー・船の改造）。解放していないものは含まない
    /// </summary>
    public static IReadOnlyList<ProgressItem> Targets(ProgressData data, Loadout loadout) =>
        loadout.Weapons.Select(ProgressCatalog.IdOf)
            .Concat(Enum.GetValues<ShipUpgrade>().Select(ProgressCatalog.IdOf))
            .Concat(loadout.WorkerIds.Prepend(loadout.CommanderId).Select(ProgressCatalog.IdOfCrew))
            .Distinct()
            .Select(ProgressCatalog.Find)
            .OfType<ProgressItem>()
            .Where(item => item.Upgrade is not null && data.IsUnlocked(item.Id))
            .ToArray();

    /// <summary>
    /// 持っているコアで買えるだけ、レベルの低いものから順に1つずつ強化する（同じレベルなら安い順、値段も同じなら武器・船・クルーの順）
    /// </summary>
    public static QuickUpgradePlan Plan(ProgressData data, Loadout loadout)
    {
        IReadOnlyList<ProgressItem> targets = Targets(data, loadout);
        ProgressData after = data;
        while (targets.Where(item => after.CanBuy(item.Id))
                   .OrderBy(item => after.LevelOf(item.Id)).ThenBy(item => after.PriceOf(item.Id))
                   .FirstOrDefault() is ProgressItem next)
        {
            after = after.Buy(next.Id);
        }
        UpgradeStep[] steps = targets
            .Select(item => new UpgradeStep(item, data.LevelOf(item.Id), after.LevelOf(item.Id)))
            .Where(step => step.After > step.Before)
            .ToArray();
        return new QuickUpgradePlan(after, data.Cores - after.Cores, steps);
    }
}
