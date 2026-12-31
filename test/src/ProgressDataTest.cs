namespace EternalJourney.Cores.Models.Progress;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class ProgressDataTest : TestClass
{
    public ProgressDataTest(Node testScene) : base(testScene) { }

    private static readonly string Cold = ProgressCatalog.IdOf(WeaponType.Cold);

    private static readonly string Hull = ProgressCatalog.IdOf(ShipUpgrade.Hull);

    private static readonly int[] WorkerIds = { 11, 13, 15, 17 };

    private static readonly string[] MigratedIds = { "Weapon.Cold", "SpSkill.Dominate", "Crew.13", "Crew.17", "Crew.3" };

    [Test]
    public void FirstPurchaseUnlocksThenLevelsUp()
    {
        int unlock = ProgressCatalog.Find(Cold)!.UnlockPrice;
        int upgrade = ProgressCatalog.Find(Cold)!.Upgrade!.PriceAt(0);
        var poor = new ProgressData { Cores = unlock - 1 };
        poor.Buy(Cold).ShouldBe(poor);

        ProgressData owned = (poor with { Cores = unlock + upgrade }).Buy(Cold);
        owned.IsUnlocked(Cold).ShouldBeTrue();
        owned.LevelOf(Cold).ShouldBe(0);
        owned.Cores.ShouldBe(upgrade);

        ProgressData strong = owned.Buy(Cold);
        strong.LevelOf(Cold).ShouldBe(1);
        strong.Cores.ShouldBe(0);
    }

    [Test]
    public void UpgradeStopsAtMaxAndGetsMoreExpensive()
    {
        UpgradeTrack track = ProgressCatalog.Find(Hull)!.Upgrade!;
        var data = new ProgressData { Cores = 1_000_000 };
        int last = 0;
        for (int i = 0; i < track.MaxLevel; i++)
        {
            int price = data.PriceOf(Hull).ShouldNotBeNull();
            price.ShouldBeGreaterThan(last);
            last = price;
            data = data.Buy(Hull);
        }
        data.PriceOf(Hull).ShouldBeNull();
        data.Buy(Hull).ShouldBe(data);
        data.StartingBonus().ShipMaxHp.ShouldBe(400f);
    }

    [Test]
    public void StartingBonusCombinesShipAndUpgrades()
    {
        var data = new ProgressData
        {
            Ship = ShipType.Assault,
            Levels = new Dictionary<string, int> { [ProgressCatalog.IdOf(ShipUpgrade.Attack)] = 2 },
        };
        ResearchBonus bonus = data.StartingBonus();
        bonus.AtkRate.ShouldBe(0.35f, 0.001f);
        bonus.ShipMaxHp.ShouldBe(-150f);
        new ProgressData().StartingBonus().ShouldBe(default);
    }

    [Test]
    public void DefaultsAreAlwaysUsable()
    {
        var data = new ProgressData();
        WeaponCatalog.DefaultLoadout.ShouldAllBe(type => data.IsUnlocked(ProgressCatalog.IdOf(type)));
        CrewCatalog.DefaultWorkers.Append(CrewCatalog.DefaultCommander)
            .ShouldAllBe(crew => data.IsUnlocked(ProgressCatalog.IdOfCrew(crew.Id)));
        using var gameRepo = new GameRepo();
        data.IsUnlocked(ProgressCatalog.IdOf(gameRepo.SelectedSpSkill)).ShouldBeTrue();
        CrewCatalog.Workers.Count(crew => data.IsUnlocked(ProgressCatalog.IdOfCrew(crew.Id)))
            .ShouldBeGreaterThanOrEqualTo(CrewCatalog.WORKER_COUNT);
        data.IsUnlocked("知らない名前").ShouldBeFalse();
    }

    [Test]
    public void OldSaveKeepsWhatItUsedAndGetsCoresForPastBattles()
    {
        var records = new PlayRecords { TotalKills = 1200, TotalBosses = 4, TotalTimeSeconds = 600.0 };
        var loadout = new Loadout
        {
            Weapons = new[] { WeaponType.Cold, WeaponType.Normal, WeaponType.Cold, WeaponType.Flame },
            SpSkill = SpSkillType.Dominate,
            CommanderId = 3,
            WorkerIds = WorkerIds,
        };

        ProgressData data = ProgressData.FromOldSave(records, loadout);

        data.Cores.ShouldBe(300);
        data.EarnRate.ShouldBe(30f);
        data.Unlocked.ShouldBe(MigratedIds, ignoreOrder: true);
        ProgressData.FromOldSave(new PlayRecords(), null).Cores.ShouldBe(0);
    }

    [Test]
    public void BrokenValuesAreRepaired()
    {
        var broken = new ProgressData
        {
            Cores = -5,
            Unlocked = null!,
            Levels = new Dictionary<string, int> { [Hull] = 999, ["なし"] = 3, [Cold] = -1 },
            Ship = ShipType.Heavy,
            EarnRate = float.NaN,
        };

        ProgressData clean = broken.Sanitize();

        clean.Cores.ShouldBe(0);
        clean.LevelOf(Hull).ShouldBe(10);
        clean.Levels.Count.ShouldBe(1);
        clean.EarnRate.ShouldBe(0f);
        // 持っていない船には乗れない
        clean.Ship.ShouldBe(ShipType.Standard);
    }

    [Test]
    public void TrainingImprovesOnlyThePassive()
    {
        CrewDefinition crew = CrewCatalog.Workers[0];
        crew.Trained(0).ShouldBe(crew);
        CrewDefinition trained = crew.Trained(5);
        trained.Passive.Value.ShouldBe(crew.Passive.Value * 1.6f, 0.0001f);
        trained.Id.ShouldBe(crew.Id);
        trained.Personality.ShouldBe(crew.Personality);
    }
}
