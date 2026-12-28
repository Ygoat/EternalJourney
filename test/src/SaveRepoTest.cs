namespace EternalJourney.App.Domain;

using System.IO;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Repositories;
using Godot;
using Shouldly;

public class SaveRepoTest : TestClass
{
    public SaveRepoTest(Node testScene) : base(testScene) { }

    private const string PATH = "user://test_save.json";

    private static string RealPath => ProjectSettings.GlobalizePath(PATH);

    private static readonly SkillType[] Skills = { SkillType.Regen, SkillType.ShipAtkUp };

    private static readonly WeaponType[] Weapons = { WeaponType.Flame, WeaponType.Cold, WeaponType.Flame, WeaponType.Normal };

    private static readonly int[] Workers = { 11, 13, 15, 18 };

    private static readonly int[] DuplicatedWorkers = { 11, 11, 12, 13 };

    private static Loadout ValidLoadout() => new()
    {
        Skills = Skills,
        SpSkill = SpSkillType.Hack,
        Weapons = Weapons,
        CommanderId = 3,
        WorkerIds = Workers,
    };

    [Setup]
    public void DeleteFiles()
    {
        foreach (string suffix in new[] { "", ".bak", ".tmp", ".broken" })
        {
            File.Delete(RealPath + suffix);
        }
    }

    [CleanupAll]
    public void CleanupAll() => DeleteFiles();

    [Test]
    public void EverythingSurvivesReload()
    {
        var repo = new SaveRepo(new SaveStore(PATH));
        repo.SetSettings(new PlaySettings { MasterVolume = 0.3f, BgmVolume = 0f, AutoMode = true, ResearchPolicy = ResearchPolicy.Attack });
        repo.SetLoadout(ValidLoadout());
        repo.RecordBattle(new BattleResult(500, 90f, 12, 1, 3));

        var loaded = new SaveRepo(new SaveStore(PATH));

        loaded.Settings.MasterVolume.ShouldBe(0.3f);
        loaded.Settings.BgmVolume.ShouldBe(0f);
        loaded.Settings.ResearchPolicy.ShouldBe(ResearchPolicy.Attack);
        loaded.Settings.AutoMode.ShouldBeTrue();
        Loadout loadout = loaded.Loadout.ShouldNotBeNull();
        loadout.Skills.ShouldBe(Skills);
        loadout.SpSkill.ShouldBe(SpSkillType.Hack);
        loadout.Weapons.ShouldBe(Weapons);
        loadout.CommanderId.ShouldBe(3);
        loadout.WorkerIds.ShouldBe(Workers);
        loaded.Records.BestScore.ShouldBe(500);
        loaded.Records.TotalKills.ShouldBe(12);
    }

    [Test]
    public void SettingsAreWrittenOnFlush()
    {
        var repo = new SaveRepo(new SaveStore(PATH));
        repo.SetSettings(repo.Settings with { MasterVolume = 0.1f });
        File.Exists(RealPath).ShouldBeFalse();
        repo.Flush();
        new SaveRepo(new SaveStore(PATH)).Settings.MasterVolume.ShouldBe(0.1f);
    }

    [Test]
    public void BestIsKeptAndTotalsAccumulate()
    {
        var repo = new SaveRepo();

        RecordOutcome first = repo.RecordBattle(new BattleResult(500, 60f, 10, 1, 3));
        RecordOutcome second = repo.RecordBattle(new BattleResult(300, 80f, 5, 0, 4));

        first.IsBestScore.ShouldBeTrue();
        second.IsBestScore.ShouldBeFalse();
        second.IsBestTime.ShouldBeTrue();
        repo.Records.BestScore.ShouldBe(500);
        repo.Records.BestTimeSeconds.ShouldBe(80f);
        repo.Records.BestThreatLevel.ShouldBe(4);
        repo.Records.TotalBattles.ShouldBe(2);
        repo.Records.TotalKills.ShouldBe(15);
        repo.Records.TotalTimeSeconds.ShouldBe(140.0);
    }

    [Test]
    public void BrokenFileFallsBackToBackup()
    {
        var repo = new SaveRepo(new SaveStore(PATH));
        repo.RecordBattle(new BattleResult(500, 60f, 10, 1, 3));
        repo.RecordBattle(new BattleResult(900, 60f, 10, 1, 3));
        File.WriteAllText(RealPath, "{ こわれている");

        // 1つ前のセーブに戻り、壊れたファイルも残す
        new SaveRepo(new SaveStore(PATH)).Records.BestScore.ShouldBe(500);
        File.Exists(RealPath + ".broken").ShouldBeTrue();
    }

    [Test]
    public void BrokenFileWithoutBackupStartsFresh()
    {
        File.WriteAllText(RealPath, "null");
        var repo = new SaveRepo(new SaveStore(PATH));
        repo.Records.TotalBattles.ShouldBe(0);
        repo.Loadout.ShouldBeNull();
        repo.Settings.MasterVolume.ShouldBe(0.8f);
    }

    [Test]
    public void InvalidLoadoutsAreRejected()
    {
        ValidLoadout().IsValid().ShouldBeTrue();
        (ValidLoadout() with { CommanderId = 99 }).IsValid().ShouldBeFalse();
        (ValidLoadout() with { WorkerIds = DuplicatedWorkers }).IsValid().ShouldBeFalse();
        (ValidLoadout() with { Weapons = new[] { WeaponType.Flame } }).IsValid().ShouldBeFalse();
        (ValidLoadout() with { SpSkill = (SpSkillType)99 }).IsValid().ShouldBeFalse();
        (ValidLoadout() with { Skills = null! }).IsValid().ShouldBeFalse();
    }
}
