namespace EternalJourney.App.Domain;

using System;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

public class ProgressRepoTest : TestClass
{
    public ProgressRepoTest(Node testScene) : base(testScene) { }

    private static readonly BattleResult Result = new(5000, 240f, 480, 2, 7);

    [Test]
    public void BattleCoresAreAddedAndSavedExceptInDebugMode()
    {
        CoreReward.ForBattle(Result).ShouldBe(80 + 50 + 21);
        var saveRepo = new SaveRepo();
        using var appRepo = new AppRepo();
        using var repo = new ProgressRepo(saveRepo, appRepo);

        repo.AddBattle(Result).Cores.ShouldBe(151);
        saveRepo.Progress.Cores.ShouldBe(151);
        saveRepo.Progress.EarnRate.ShouldBe(151f / 4f, 0.01f);

        appRepo.StartDebugMode();
        repo.AddBattle(Result).Cores.ShouldBe(0);
        saveRepo.Progress.Cores.ShouldBe(151);
    }

    [Test]
    public void DebugModeCanUseEverythingWithoutOwningIt()
    {
        string id = ProgressCatalog.IdOf(WeaponType.PiercingLaser);
        using ProgressRepo fresh = TestProgress.Fresh();
        fresh.CanUse(id).ShouldBeFalse();
        using ProgressRepo debug = TestProgress.Everything();
        debug.CanUse(id).ShouldBeTrue();
        debug.Progress.Value.IsUnlocked(id).ShouldBeFalse();
    }

    [Test]
    public void ShipMustBeOwnedToBoard()
    {
        using ProgressRepo repo = TestProgress.Fresh(new ProgressData { Cores = 100_000 });
        repo.SelectShip(ShipType.Heavy);
        repo.Ship.Type.ShouldBe(ShipType.Standard);
        repo.TryBuy(ProgressCatalog.IdOf(ShipType.Heavy)).ShouldBeTrue();
        repo.SelectShip(ShipType.Heavy);
        repo.Ship.Type.ShouldBe(ShipType.Heavy);
    }

    [Test]
    public void WeaponLevelMultipliesItsOwnPower()
    {
        using ProgressRepo repo = TestProgress.Fresh(new ProgressData { Cores = 100_000 });
        repo.TryBuy(ProgressCatalog.IdOf(WeaponType.Normal)).ShouldBeTrue();
        repo.WeaponAtkMultiplier(WeaponType.Normal).ShouldBe(
            WeaponCatalog.PLAYER_DAMAGE * WeaponCatalog.Get(WeaponType.Normal).AtkMultiplier * 1.06f, 0.0001f);
        repo.WeaponAtkMultiplier(WeaponType.Explosion).ShouldBe(
            WeaponCatalog.PLAYER_DAMAGE * WeaponCatalog.Get(WeaponType.Explosion).AtkMultiplier, 0.0001f);
    }

    [Test]
    public void AwayTimePaysAQuarterUpToEightHours()
    {
        var clock = new TestProgress.Clock();
        DateTimeOffset left = clock.Now;
        var data = new ProgressData { EarnRate = 40f, LastSeen = left };

        CoreReward.ForAway(left, left.AddMinutes(9), 40f).ShouldBeNull();
        // 時計が戻っている・まだ遊んでいない
        CoreReward.ForAway(left, left.AddHours(-5), 40f).ShouldBeNull();
        CoreReward.ForAway(null, left, 40f).ShouldBeNull();
        CoreReward.ForAway(left, left.AddHours(5), 0f).ShouldBeNull();

        clock.Now = left.AddHours(2);
        using ProgressRepo two = TestProgress.Fresh(data, clock);
        two.PendingOffline.ShouldNotBeNull().Cores.ShouldBe(1200);

        clock.Now = left.AddDays(3);
        using ProgressRepo days = TestProgress.Fresh(data, clock);
        days.PendingOffline.ShouldNotBeNull().ShouldBe(new OfflineReward(TimeSpan.FromHours(8), 4800));
    }

    [Test]
    public void OfflineRewardIsPaidOnceAndSurvivesQuittingBeforeClaim()
    {
        var clock = new TestProgress.Clock();
        DateTimeOffset left = clock.Now;
        var saveRepo = new SaveRepo();
        saveRepo.SetProgress(new ProgressData { EarnRate = 40f, LastSeen = left });
        using var appRepo = new AppRepo();
        clock.Now = left.AddHours(1);

        // 受け取らずに終えても、次の起動でもらえる
        using (var first = new ProgressRepo(saveRepo, appRepo, clock))
        {
            first.Touch();
        }
        using (var second = new ProgressRepo(saveRepo, appRepo, clock))
        {
            second.PendingOffline.ShouldNotBeNull();
            second.ClaimOffline();
            second.ClaimOffline();
            second.Progress.Value.Cores.ShouldBe(600);
        }
        using var third = new ProgressRepo(saveRepo, appRepo, clock);
        third.PendingOffline.ShouldBeNull();
        saveRepo.Progress.Cores.ShouldBe(600);
    }
}
