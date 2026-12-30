namespace EternalJourney.App.Domain;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class QuickUpgradeTest : TestClass
{
    public QuickUpgradeTest(Node testScene) : base(testScene) { }

    private static readonly Loadout Build = new GameRepo().ToLoadout() with
    {
        Weapons = new[] { WeaponType.Normal, WeaponType.Laser, WeaponType.Flame, WeaponType.Normal },
    };

    /// <summary>
    /// 積んでいる武器・乗っているクルー・船の改造だけが対象で、解放は買わない
    /// </summary>
    [Test]
    public void OnlyEquippedAndUnlockedItemsAreTargets()
    {
        string[] ids = QuickUpgrade.Targets(new ProgressData(), Build).Select(item => item.Id).ToArray();

        ids.ShouldBeUnique();
        ids.Count(id => id.StartsWith("Weapon.")).ShouldBe(3);
        ids.Count(id => id.StartsWith("Upgrade.")).ShouldBe(7);
        ids.Count(id => id.StartsWith("Crew.")).ShouldBe(5);

        // 解放していない武器が入っていても、解放にコアを使わない
        QuickUpgradePlan plan = QuickUpgrade.Plan(
            new ProgressData { Cores = 100000 }, Build with { Weapons = Enumerable.Repeat(WeaponType.MegaBeam, 4).ToArray() });
        plan.After.IsUnlocked(ProgressCatalog.IdOf(WeaponType.MegaBeam)).ShouldBeFalse();
        plan.Steps.ShouldAllBe(step => step.Item.Kind != ProgressKind.Weapon);
    }

    /// <summary>
    /// どの量のコアでも、レベルの差が開かないように配る
    /// </summary>
    [Test]
    public void CoresAreSpreadEvenly()
    {
        foreach (long cores in new long[] { 100, 480, 1000, 2500 })
        {
            QuickUpgradePlan plan = QuickUpgrade.Plan(new ProgressData { Cores = cores }, Build);
            int[] levels = QuickUpgrade.Targets(plan.After, Build).Select(item => plan.After.LevelOf(item.Id)).ToArray();

            (levels.Max() - levels.Min()).ShouldBeLessThanOrEqualTo(1);
            plan.After.Cores.ShouldBe(cores - plan.Cost);
            plan.After.Cores.ShouldBeGreaterThanOrEqualTo(0);
            // もう買えるものは残っていない
            QuickUpgrade.Plan(plan.After, Build).HasSteps.ShouldBeFalse();
        }
    }

    /// <summary>
    /// 遅れているものから先に追いつかせる
    /// </summary>
    [Test]
    public void LaggingItemsCatchUpFirst()
    {
        string flame = ProgressCatalog.IdOf(WeaponType.Flame);
        ProgressItem[] targets = QuickUpgrade.Targets(new ProgressData(), Build).ToArray();
        Dictionary<string, int> levels = targets.ToDictionary(item => item.Id, item => item.Id == flame ? 0 : 3);
        var data = new ProgressData { Levels = levels };
        data = data with { Cores = data.PriceOf(flame)!.Value };

        QuickUpgradePlan plan = QuickUpgrade.Plan(data, Build);

        UpgradeStep step = plan.Steps.ShouldHaveSingleItem();
        step.Item.Id.ShouldBe(flame);
        (step.Before, step.After).ShouldBe((0, 1));
        step.EffectText.ShouldBe("威力 +0% → +6%");
        plan.After.Cores.ShouldBe(0);
    }

    [Test]
    public void EverythingStopsAtMaxLevel()
    {
        QuickUpgradePlan plan = QuickUpgrade.Plan(new ProgressData { Cores = 10_000_000 }, Build);
        plan.Steps.ShouldAllBe(step => step.After == step.Item.Upgrade!.MaxLevel);
        plan.Steps.Count.ShouldBe(15);
    }

    [Test]
    public void ApplyingSavesProgressExceptInDebugMode()
    {
        var saveRepo = new SaveRepo();
        saveRepo.SetProgress(new ProgressData { Cores = 300 });
        var appRepo = new AppRepo();
        using var progress = new ProgressRepo(saveRepo, appRepo);

        QuickUpgradePlan plan = progress.ApplyQuickUpgrade(Build);
        plan.HasSteps.ShouldBeTrue();
        progress.Progress.Value.Cores.ShouldBe(300 - plan.Cost);
        saveRepo.Progress.Levels.Count.ShouldBe(plan.Steps.Count);

        saveRepo.SetProgress(new ProgressData { Cores = 300 });
        using var debug = new ProgressRepo(saveRepo, appRepo);
        appRepo.StartDebugMode();
        debug.ApplyQuickUpgrade(Build).HasSteps.ShouldBeFalse();
        debug.Progress.Value.Cores.ShouldBe(300);
    }
}
