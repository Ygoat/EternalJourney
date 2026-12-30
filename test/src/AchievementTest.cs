namespace EternalJourney.Cores.Models.Progress;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;
using Godot;
using Shouldly;

public class AchievementTest : TestClass
{
    public AchievementTest(Node testScene) : base(testScene) { }

    private static readonly string[] NeedManyBattles = { "Battles10", "Battles100" };

    private static readonly string[] FirstBattle = { "Kills100" };

    private static readonly string[] OldRecords = { "Kills100", "Kills1000", "Boss1", "Survive5" };

    private static readonly BattleResult First = new(500, 90f, 120, 0, 2);

    [Test]
    public void CatalogIsConsistent()
    {
        AchievementCatalog.All.Count.ShouldBeInRange(18, 25);
        AchievementCatalog.All.Select(achievement => achievement.Id).ShouldBeUnique();
        var empty = new ProgressData();
        foreach (AchievementDefinition achievement in AchievementCatalog.All)
        {
            achievement.Cores.ShouldBeGreaterThan(0, achievement.Id);
            // 始めたばかりで達成しているものはなく、どれも届く目標になっている
            achievement.IsDone(new PlayRecords(), empty).ShouldBeFalse(achievement.Id);
        }
        // 数を集める目標は、図鑑や解放で実際に届く
        var codex = new Dictionary<string, int>(CodexCatalog.All.Select(entry => KeyValuePair.Create(entry.Id, 1)));
        foreach (Status.StatusReaction reaction in System.Enum.GetValues<Status.StatusReaction>())
        {
            codex[CodexCatalog.IdOf(reaction)] = 1;
        }
        var full = new ProgressData
        {
            Codex = codex,
            Unlocked = ProgressCatalog.All.Select(item => item.Id).ToArray(),
            Levels = ProgressCatalog.All.Where(item => item.Upgrade is not null).ToDictionary(item => item.Id, item => item.Upgrade!.MaxLevel),
            ClearedStages = StageCatalog.All.Select(stage => stage.Id).ToArray(),
        };
        var records = new PlayRecords().Add(new BattleResult(1, 3600f, 100_000, 100, 30));
        AchievementCatalog.All.Where(achievement => !achievement.IsDone(records, full)).Select(achievement => achievement.Id)
            .ShouldBe(NeedManyBattles, ignoreOrder: true);
    }

    [Test]
    public void BattleReportsOnlyNewAchievements()
    {
        var saveRepo = new SaveRepo();
        using var appRepo = new AppRepo();
        using var repo = new ProgressRepo(saveRepo, appRepo);

        saveRepo.RecordBattle(First);
        repo.AddBattle(First).Achieved!.Select(achievement => achievement.Id).ShouldBe(FirstBattle);
        saveRepo.RecordBattle(First);
        repo.AddBattle(First).Achieved!.ShouldBeEmpty();
    }

    [Test]
    public void RewardsArePaidOnceAndSaved()
    {
        var saveRepo = new SaveRepo();
        using var appRepo = new AppRepo();
        // 実績ができる前の記録でも、遡って受け取れる
        saveRepo.RecordBattle(new BattleResult(9000, 310f, 1500, 2, 9));
        using var repo = new ProgressRepo(saveRepo, appRepo);
        repo.ClaimableAchievements.Select(achievement => achievement.Id)
            .ShouldBe(OldRecords);

        long before = repo.Progress.Value.Cores;
        repo.ClaimAchievements().ShouldBe(20 + 60 + 30 + 40);
        repo.Progress.Value.Cores.ShouldBe(before + 150);
        repo.ClaimableAchievements.ShouldBeEmpty();
        repo.ClaimAchievements().ShouldBe(0);
        repo.StateOf(AchievementCatalog.Find("Kills100")!).ShouldBe(new AchievementState(100, true, true));

        // 読み直しても、もう一度は受け取れない
        using var again = new ProgressRepo(saveRepo, appRepo);
        again.ClaimAchievements().ShouldBe(0);
    }

    [Test]
    public void DebugBattleLeavesNoTrace()
    {
        using ProgressRepo repo = TestProgress.Everything();
        BattleReward reward = repo.AddBattle(First with { Findings = new Dictionary<string, int> { ["Enemy.Normal"] = 9 } });
        reward.Achieved.ShouldBeNull();
        repo.Progress.Value.Codex.ShouldBeEmpty();
    }
}
