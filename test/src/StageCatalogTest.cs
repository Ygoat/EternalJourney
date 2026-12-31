namespace EternalJourney.Cores.Models.Stages;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using Godot;
using Shouldly;

public class StageCatalogTest : TestClass
{
    public StageCatalogTest(Node testScene) : base(testScene) { }

    [Test]
    public void StagesAreInOrderAndEachHasItsOwnBossAndSong()
    {
        StageCatalog.All.Select(stage => stage.Id).ShouldBe(Enum.GetValues<StageId>());
        // ボスは各ステージに3体ずつ、すべて違う機体
        StageCatalog.All.ShouldAllBe(stage => stage.Bosses.Count == 3);
        StageCatalog.All.SelectMany(stage => stage.Bosses).ShouldBe(Enum.GetValues<BossKind>(), ignoreOrder: true);
        EnemyCatalog.Bosses.Select(boss => boss.Name).Distinct().Count().ShouldBe(EnemyCatalog.Bosses.Count);
        StageCatalog.All.Select(stage => stage.Track).Distinct().Count().ShouldBe(StageCatalog.All.Count);
        for (int i = 1; i < StageCatalog.All.Count; i++)
        {
            // 先のステージほど手強く、稼ぎもよい
            StageCatalog.All[i].HpMultiplier.ShouldBeGreaterThan(StageCatalog.All[i - 1].HpMultiplier);
            StageCatalog.All[i].AtkMultiplier.ShouldBeGreaterThan(StageCatalog.All[i - 1].AtkMultiplier);
            StageCatalog.All[i].CoreMultiplier.ShouldBeGreaterThan(StageCatalog.All[i - 1].CoreMultiplier);
        }
        StageCatalog.Previous(StageId.Asteroid).ShouldBeNull();
        StageCatalog.Next(StageId.Fortress).ShouldBeNull();
    }

    [Test]
    public void FeaturedEnemiesAppearEarlierAndMoreOften()
    {
        StageDefinition nebula = StageCatalog.Get(StageId.Nebula);
        foreach (EnemyKind kind in nebula.Featured)
        {
            EnemyWave.UnlockLevel(kind, nebula).ShouldBeLessThanOrEqualTo(EnemyWave.UnlockLevel(kind));
        }
        var random = new Random(6);
        int Count(StageDefinition? stage) =>
            Enumerable.Range(0, 2000).Count(_ => EnemyWave.PickKind(8, random, stage) == EnemyKind.Orbit);
        Count(nebula).ShouldBeGreaterThan((int)(Count(null) * 1.5f));
        EnemyWave.BossBuff(0, 2, nebula).HpMultiplier.ShouldBe(EnemyWave.BossBuff(0, 2).HpMultiplier * nebula.HpMultiplier, 0.01f);
    }

    [Test]
    public void BeatingTheBossOpensOnlyTheNextStageOnce()
    {
        using ProgressRepo repo = TestProgress.Fresh();
        repo.CanEnter(StageId.Nebula).ShouldBeFalse();
        repo.AddBattle(new BattleResult(100, 90f, 40, 0, 3)).OpenedStage.ShouldBeNull();

        var won = new BattleResult(100, 90f, 40, 1, 3);
        repo.AddBattle(won).OpenedStage!.Id.ShouldBe(StageId.Nebula);
        repo.AddBattle(won).OpenedStage.ShouldBeNull();
        repo.CanEnter(StageId.Nebula).ShouldBeTrue();
        repo.CanEnter(StageId.Graveyard).ShouldBeFalse();

        // 最後のステージのボスを倒しても、開くものはない
        repo.AddBattle(won with { Stage = StageId.Fortress }).OpenedStage.ShouldBeNull();
    }

    [Test]
    public void LaterStagesPayMoreCores()
    {
        var result = new BattleResult(5000, 240f, 400, 2, 7);
        CoreReward.ForBattle(result with { Stage = StageId.Fortress })
            .ShouldBe((int)(CoreReward.ForBattle(result) * StageCatalog.Get(StageId.Fortress).CoreMultiplier));
    }
}
