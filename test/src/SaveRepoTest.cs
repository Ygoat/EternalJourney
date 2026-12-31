namespace EternalJourney.App.Domain;

using System;
using System.IO;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Display;
using EternalJourney.Cores.Models.Launch;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Repositories;
using Godot;
using Shouldly;

public class SaveRepoTest : TestClass
{
    public SaveRepoTest(Node testScene) : base(testScene) { }

    private const string PATH = "user://test_save.json";

    private static string RealPath => ProjectSettings.GlobalizePath(PATH);

    private static readonly SkillType[] Skills = { SkillType.Regenerate, SkillType.PowerShot };

    private static readonly WeaponType[] Weapons = { WeaponType.Flame, WeaponType.Cold, WeaponType.Flame, WeaponType.Normal };

    private static readonly int[] Workers = { 11, 13, 15, 18 };

    private static readonly int[] DuplicatedWorkers = { 11, 11, 12, 13 };

    private static Loadout ValidLoadout() => new()
    {
        Skills = Skills,
        SpSkill = SpSkillType.Dominate,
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
        repo.SetSettings(new PlaySettings { MasterVolume = 0.3f, BgmVolume = 0f, SeVolume = 0.4f, AutoMode = true, ResearchPolicy = ResearchPolicy.Attack, AutoQuickUpgrade = true });
        repo.SetLoadout(ValidLoadout());
        repo.RecordBattle(new BattleResult(500, 90f, 12, 1, 3));

        var loaded = new SaveRepo(new SaveStore(PATH));

        loaded.Settings.MasterVolume.ShouldBe(0.3f);
        loaded.Settings.BgmVolume.ShouldBe(0f);
        loaded.Settings.SeVolume.ShouldBe(0.4f);
        loaded.Settings.ResearchPolicy.ShouldBe(ResearchPolicy.Attack);
        loaded.Settings.AutoMode.ShouldBeTrue();
        loaded.Settings.AutoQuickUpgrade.ShouldBeTrue();
        Loadout loadout = loaded.Loadout.ShouldNotBeNull();
        loadout.Skills.ShouldBe(Skills);
        loadout.SpSkill.ShouldBe(SpSkillType.Dominate);
        loadout.Weapons.ShouldBe(Weapons);
        loadout.CommanderId.ShouldBe(3);
        loadout.WorkerIds.ShouldBe(Workers);
        loaded.Records.BestScore.ShouldBe(500);
        loaded.Records.TotalKills.ShouldBe(12);
    }

    /// <summary>
    /// ビルドの枠は 10 個。保存した枠だけが残り、使えない中身や足りない枠は読み込むときに直す
    /// </summary>
    [Test]
    public void BuildsSurviveReloadAndBrokenOnesAreDropped()
    {
        var repo = new SaveRepo(new SaveStore(PATH));
        repo.Builds.Count.ShouldBe(BuildSlots.COUNT);
        repo.SetSettings(repo.Settings with { WindowSize = WindowSize.Large });
        int changed = 0;
        repo.BuildsChanged += () => changed++;
        repo.SetBuild(0, ValidLoadout());
        repo.SetBuild(9, ValidLoadout() with { SpSkill = SpSkillType.Annihilate });
        repo.SetBuild(4, ValidLoadout() with { WorkerIds = DuplicatedWorkers });
        changed.ShouldBe(3);

        var loaded = new SaveRepo(new SaveStore(PATH));
        loaded.Settings.WindowSize.ShouldBe(WindowSize.Large);
        loaded.Builds.Count.ShouldBe(BuildSlots.COUNT);
        loaded.Builds.Find(ValidLoadout()).ShouldBe(0);
        loaded.Builds.Find(ValidLoadout() with { SpSkill = SpSkillType.Annihilate }).ShouldBe(9);
        loaded.Builds.Find(ValidLoadout() with { CommanderId = 1 }).ShouldBe(-1);
        loaded.Builds[4].ShouldBeNull();
        BuildSlots.Sanitize(null).Count.ShouldBe(BuildSlots.COUNT);
        BuildSlots.Sanitize(new[] { ValidLoadout() }).Count.ShouldBe(BuildSlots.COUNT);

        // データを消すと、ビルドも消える
        loaded.Erase();
        loaded.Builds.ShouldAllBe(build => build == null);
        loaded.Settings.WindowSize.ShouldBe(WindowSize.Large);
    }

    /// <summary>
    /// 版2のセーブにある前のスキルは、近いものに読み替える。重なった枠は別のスキルで埋め、SPスキルに払ったコアの差額は返す
    /// </summary>
    [Test]
    public void OldSkillNamesAreMigrated()
    {
        File.WriteAllText(RealPath, """
            {
              "Version": 2,
              "Loadout": {
                "Stage": "Asteroid", "Skills": ["ShipAtkUp", "WeaponAtkUp", "Vampire", "Heal"], "SpSkill": "SolarFlare",
                "Weapons": ["Normal", "Laser", "Flame", "Normal"], "CommanderId": 3, "WorkerIds": [11, 13, 15, 18]
              },
              "Records": { "BestScore": 700 },
              "Progress": {
                "Cores": 1000,
                "Unlocked": ["Weapon.Cold", "SpSkill.SolarFlare", "SpSkill.Hack", "SpSkill.VirusStorm", "SpSkill.MeteorRain", "SpSkill.AbsoluteZero"]
              }
            }
            """);
        var repo = new SaveRepo(new SaveStore(PATH));
        Loadout loadout = repo.Loadout.ShouldNotBeNull();
        loadout.SpSkill.ShouldBe(SpSkillType.Hellfire);
        loadout.Skills.Count.ShouldBe(4);
        loadout.Skills.ShouldBeUnique();
        loadout.Skills.ShouldContain(SkillType.PowerShot);
        loadout.Skills.ShouldContain(SkillType.Drain);
        loadout.Skills.ShouldContain(SkillType.Regenerate);
        repo.Records.BestScore.ShouldBe(700);

        ProgressData progress = repo.Progress;
        progress.IsUnlocked("Weapon.Cold").ShouldBeTrue();
        progress.IsUnlocked("SpSkill.Hellfire").ShouldBeTrue();
        progress.IsUnlocked("SpSkill.Dominate").ShouldBeTrue();
        progress.IsUnlocked("SpSkill.AbsoluteZero").ShouldBeTrue();
        progress.Unlocked.Count.ShouldBe(4);
        // 流星雨は丸ごと、重なったウイルスの嵐も丸ごと、絶対零度は値下がりした分だけ戻る
        progress.Cores.ShouldBe(1000 + 250 + 360 + (280 - 160));

        // 書き直した後のセーブで、もう一度返すことはない
        repo.SetLoadout(loadout);
        new SaveRepo(new SaveStore(PATH)).Progress.Cores.ShouldBe(progress.Cores);
    }

    [Test]
    public void ProgressSurvivesReload()
    {
        var clock = new TestProgress.Clock();
        var repo = new SaveRepo(new SaveStore(PATH));
        repo.SetProgress(new ProgressData { Cores = 5000 }
            .Buy("Ship.Assault").Buy("Weapon.Normal").Buy("Weapon.Normal") with { Ship = ShipType.Assault, LastSeen = clock.Now, EarnRate = 12.5f, ClearedStages = new[] { StageId.Asteroid, StageId.Nebula } });

        ProgressData loaded = new SaveRepo(new SaveStore(PATH)).Progress;

        loaded.Cores.ShouldBe(repo.Progress.Cores);
        loaded.Ship.ShouldBe(ShipType.Assault);
        loaded.LevelOf("Weapon.Normal").ShouldBe(2);
        loaded.LastSeen.ShouldBe(clock.Now);
        loaded.EarnRate.ShouldBe(12.5f);
        loaded.IsOpen(StageId.Graveyard).ShouldBeTrue();
        loaded.IsOpen(StageId.Fortress).ShouldBeFalse();
    }

    [Test]
    public void OldSaveIsMigratedOnce()
    {
        // 進み具合がなかった頃（版 1）のファイル
        File.WriteAllText(RealPath, """
            { "Version": 1,
              "Settings": { "MasterVolume": 0.5 },
              "Loadout": { "Skills": ["Regen"], "SpSkill": "Barrier", "Weapons": ["Cold", "Cold", "Normal", "Normal"], "CommanderId": 1, "WorkerIds": [11, 12, 14, 18] },
              "Records": { "BestScore": 900, "TotalBattles": 3, "TotalKills": 600, "TotalBosses": 2, "TotalTimeSeconds": 300 } }
            """);
        var repo = new SaveRepo(new SaveStore(PATH));
        repo.Records.BestScore.ShouldBe(900);
        repo.Settings.MasterVolume.ShouldBe(0.5f);
        // SE の設定がなかった頃のセーブは、今までと同じ大きさで鳴る
        repo.Settings.SeVolume.ShouldBe(1f);
        repo.Loadout.ShouldNotBeNull().Stage.ShouldBe(StageId.Asteroid);
        // 前にボスを倒していれば、次のステージは開いている
        repo.Progress.IsOpen(StageId.Nebula).ShouldBeTrue();
        repo.Progress.IsOpen(StageId.Graveyard).ShouldBeFalse();
        repo.Progress.Cores.ShouldBe(150);
        repo.Progress.IsUnlocked("Weapon.Cold").ShouldBeTrue();
        // 前の「バリア」は、今の「要塞」になる
        repo.Loadout.ShouldNotBeNull().SpSkill.ShouldBe(SpSkillType.Fortress);
        repo.Progress.IsUnlocked("SpSkill.Fortress").ShouldBeTrue();
        repo.Progress.IsUnlocked("Crew.18").ShouldBeTrue();
        repo.Progress.IsUnlocked("Weapon.Explosion").ShouldBeFalse();

        // 使ったコアが、読み直しても戻らない
        repo.SetProgress(repo.Progress with { Cores = 10 });
        new SaveRepo(new SaveStore(PATH)).Progress.Cores.ShouldBe(10);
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

    /// <summary>
    /// 戦歴は新しい順に 10 件まで残り、読み直しても構成と内訳が戻る
    /// </summary>
    [Test]
    public void HistoryKeepsTheLastTenBattles()
    {
        var repo = new SaveRepo(new SaveStore(PATH));
        repo.SetLoadout(ValidLoadout());
        for (int i = 1; i <= 12; i++)
        {
            repo.RecordBattle(new BattleResult(i * 100, 60f, 10, 1, 3, Sunk: true, Damage: new DamageReport(
                new[] { new DamageShare("通常砲", "", 50f, true) }, 4, 10f)));
        }

        var loaded = new SaveRepo(new SaveStore(PATH));
        loaded.History.Count.ShouldBe(BattleHistory.MAX);
        loaded.History[0].Score.ShouldBe(1200);
        loaded.History[^1].Score.ShouldBe(300);
        loaded.History[0].Sunk.ShouldBeTrue();
        loaded.History[0].Loadout!.SameAs(ValidLoadout()).ShouldBeTrue();
        loaded.History[0].Damage!.Shares[0].Damage.ShouldBe(50f);
        (DateTimeOffset.Now - loaded.History[0].EndedAt).TotalMinutes.ShouldBeInRange(0, 5);

        loaded.Erase();
        loaded.History.ShouldBeEmpty();
    }

    /// <summary>
    /// 戦歴のない古いセーブも読め、使えない中身は捨てる
    /// </summary>
    [Test]
    public void BrokenHistoryIsCleaned()
    {
        File.WriteAllText(RealPath, """{"Version":3}""");
        new SaveRepo(new SaveStore(PATH)).History.ShouldBeEmpty();

        File.WriteAllText(RealPath, """
            {"Version":3,"History":[null,{"Stage":99,"Score":1},
            {"Score":7,"Loadout":{"Weapons":["Normal"]},"Damage":{"Shares":null}}]}
            """);
        BattleRecord record = new SaveRepo(new SaveStore(PATH)).History.Single();
        record.Score.ShouldBe(7);
        record.Loadout.ShouldBeNull();
        record.Damage.ShouldBeNull();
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
        (ValidLoadout() with { Stage = (StageId)9 }).IsValid().ShouldBeFalse();
        (ValidLoadout() with { Skills = null! }).IsValid().ShouldBeFalse();
    }

    [Test]
    public void CrashSiteIsKeptUntilTheNextLaunch()
    {
        var repo = new SaveRepo(new SaveStore(PATH));
        repo.CrashSite.ShouldBeNull();
        repo.SetCrashSite(CrashSite.Ocean);
        new SaveRepo(new SaveStore(PATH)).CrashSite.ShouldBe(CrashSite.Ocean);
        repo.SetCrashSite(null);
        new SaveRepo(new SaveStore(PATH)).CrashSite.ShouldBeNull();
    }

    /// <summary>
    /// 消去したら控えからも戻らず、設定だけが残る
    /// </summary>
    [Test]
    public void EraseRemovesEverythingButSettings()
    {
        var repo = new SaveRepo(new SaveStore(PATH));
        repo.SetSettings(repo.Settings with { MasterVolume = 0.4f });
        repo.SetProgress(new ProgressData { Cores = 500 });
        repo.RecordBattle(new BattleResult(500, 60f, 5, 0, 1));
        // 2回書いて、控えも作っておく
        repo.RecordBattle(new BattleResult(700, 60f, 5, 0, 1));
        repo.Flush();

        repo.Erase();
        repo.Records.TotalBattles.ShouldBe(0);

        var loaded = new SaveRepo(new SaveStore(PATH));
        loaded.Records.TotalBattles.ShouldBe(0);
        loaded.Progress.Cores.ShouldBe(0);
        loaded.Loadout.ShouldBeNull();
        loaded.Settings.MasterVolume.ShouldBe(0.4f);
    }
}
