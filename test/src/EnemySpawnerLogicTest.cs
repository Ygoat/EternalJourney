namespace EternalJourney.EnemySpawner.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Stages;
using Godot;
using Shouldly;

public class EnemySpawnerLogicTest : TestClass
{
    public EnemySpawnerLogicTest(Node testScene) : base(testScene) { }

    private sealed class Recorder
    {
        public readonly List<EnemySpawnerLogic.Output.SpawnEnemy> Spawned = new();
        public readonly List<EnemySpawnerLogic.Output.SpawnBoss> Bosses = new();
        public readonly List<EnemySpawnerLogic.Output.SpawnSplit> Splits = new();
    }

    private static EnemySpawnerLogic Create(BattleRepo repo, Recorder rec, bool engaged = true)
    {
        var logic = new EnemySpawnerLogic();
        logic.Set<IBattleRepo>(repo);
        logic.Set(new Random(4));
        var binding = logic.Bind();
        binding
            .OnOutput((in EnemySpawnerLogic.Output.SpawnEnemy o) => rec.Spawned.Add(o))
            .OnOutput((in EnemySpawnerLogic.Output.SpawnSplit o) => rec.Splits.Add(o))
            .OnOutput((in EnemySpawnerLogic.Output.SpawnBoss o) => rec.Bosses.Add(o));
        if (engaged)
        {
            logic.Start<EnemySpawnerState.Running>();
        }
        else
        {
            logic.Start<EnemySpawnerState.Standby>();
        }
        return logic;
    }

    private static void Run(EnemySpawnerLogic logic, float seconds, float step = 0.1f)
    {
        int frames = (int)MathF.Round(seconds / step);
        for (int i = 0; i < frames; i++)
        {
            logic.Input(new EnemySpawnerLogic.Input.PhysicsProcess(step));
        }
    }

    [Test]
    public void WaitsForEngagementThenSpawnsAtOnce()
    {
        using var repo = new BattleRepo();
        var rec = new Recorder();
        var logic = Create(repo, rec, engaged: false);

        Run(logic, 30f);
        rec.Spawned.ShouldBeEmpty();
        repo.StartEngagement();
        Run(logic, 0.2f);
        rec.Spawned.Count.ShouldBe(1);
        // 待っていた時間は経過時間に入らない
        logic.Get<EnemySpawnerLogic.Clock>().Elapsed.ShouldBeLessThan(0.3f);
        logic.Dispose();
    }

    [Test]
    public void OnlyBasicEnemiesAtFirstThenMoreKindsAndFasterSpawns()
    {
        using var repo = new BattleRepo();
        var rec = new Recorder();
        var logic = Create(repo, rec);

        Run(logic, EnemyWave.LEVEL_DURATION - 1f);
        rec.Spawned.ShouldAllBe(s => s.Kind == EnemyKind.Normal);
        int early = rec.Spawned.Count;
        repo.ThreatLevel.Value.ShouldBe(0);

        // 40〜80秒（レベル1）は、最初の40秒より多く・種類も増える
        rec.Spawned.Clear();
        Run(logic, EnemyWave.LEVEL_DURATION + 1f);
        rec.Spawned.Count.ShouldBeGreaterThan(early);
        rec.Spawned.Select(s => s.Kind).Distinct().Count().ShouldBeGreaterThan(1);

        // 120秒を過ぎるとレベル3。敵の攻撃力も上がる
        Run(logic, EnemyWave.LEVEL_DURATION + 1f);
        repo.ThreatLevel.Value.ShouldBe(3);
        repo.EnemyThreatAtkMultiplier.ShouldBe(EnemyWave.AtkMultiplier(3), 0.0001f);
        logic.Dispose();
    }

    [Test]
    public void WarningComesBeforeBossAndBossFightSlowsMinions()
    {
        using var repo = new BattleRepo();
        var rec = new Recorder();
        int warnings = 0;
        float lastHp = -1f;
        repo.BossWarning += () => warnings++;
        repo.BossHpChanged += (current, max) => lastHp = current / max;
        var logic = Create(repo, rec);

        Run(logic, EnemyWave.FIRST_BOSS_TIME + 0.2f);
        logic.State.ShouldBeOfType<EnemySpawnerState.Warning>();
        warnings.ShouldBe(1);
        rec.Bosses.ShouldBeEmpty();

        // 警告中は雑魚を出さない
        rec.Spawned.Clear();
        Run(logic, EnemyWave.WARNING_DURATION);
        rec.Bosses.Count.ShouldBe(1);
        rec.Bosses[0].Buff.GunCount.ShouldBe(EnemyBuff.ALL_GUNS);
        lastHp.ShouldBe(1f);
        logic.State.ShouldBeOfType<EnemySpawnerState.BossFight>();
        rec.Spawned.ShouldBeEmpty();

        // ボス戦中は雑魚の出現が控えめ
        Run(logic, 20f);
        int duringBoss = rec.Spawned.Count;
        int level = repo.ThreatLevel.Value;
        duringBoss.ShouldBeLessThan((int)(20f / EnemyWave.SpawnInterval(level) * 0.6f));
        duringBoss.ShouldBeGreaterThan(0);
        logic.Dispose();
    }

    [Test]
    public void SplittersBreakIntoFragmentsOnceEvenAfterTheStateChanges()
    {
        using var repo = new BattleRepo();
        var rec = new Recorder();
        var logic = Create(repo, rec);
        Enemy.Standard.StandardEnemy splitter = GD.Load<PackedScene>("res://src/enemy/16_SplitterEnemy.tscn").Instantiate<Enemy.Standard.StandardEnemy>();
        Enemy.Standard.StandardEnemy fragment = GD.Load<PackedScene>("res://src/enemy/17_FragmentEnemy.tscn").Instantiate<Enemy.Standard.StandardEnemy>();

        repo.OnEnemyDestroyed(splitter);
        rec.Splits.Count.ShouldBe(1);
        rec.Splits[0].Kind.ShouldBe(EnemyKind.Fragment);
        rec.Splits[0].Offsets.Count.ShouldBe(EnemyWave.SPLIT_COUNT);
        // 分裂体は、もう分裂しない
        repo.OnEnemyDestroyed(fragment);
        rec.Splits.Count.ShouldBe(1);

        // 警告・ボス戦へ移っても、購読が重なったり消えたりしない
        Run(logic, EnemyWave.FIRST_BOSS_TIME + 0.2f);
        logic.State.ShouldBeOfType<EnemySpawnerState.Warning>();
        repo.OnEnemyDestroyed(splitter);
        rec.Splits.Count.ShouldBe(2);
        Run(logic, EnemyWave.WARNING_DURATION);
        logic.State.ShouldBeOfType<EnemySpawnerState.BossFight>();
        repo.OnEnemyDestroyed(splitter);
        rec.Splits.Count.ShouldBe(3);

        splitter.Free();
        fragment.Free();
        logic.Dispose();
    }

    [Test]
    public void DefeatingBossSchedulesTheNextOne()
    {
        using var repo = new BattleRepo();
        var rec = new Recorder();
        int defeated = 0;
        repo.BossDefeated += () => defeated++;
        var logic = Create(repo, rec);
        Run(logic, EnemyWave.FIRST_BOSS_TIME + EnemyWave.WARNING_DURATION + 0.5f);
        logic.State.ShouldBeOfType<EnemySpawnerState.BossFight>();

        logic.Input(new EnemySpawnerLogic.Input.BossDefeated());

        defeated.ShouldBe(1);
        logic.State.ShouldBeOfType<EnemySpawnerState.Running>();
        Run(logic, EnemyWave.BOSS_INTERVAL - 1f);
        logic.State.ShouldBeOfType<EnemySpawnerState.Running>();
        Run(logic, 1.5f);
        logic.State.ShouldBeOfType<EnemySpawnerState.Warning>();
        Run(logic, EnemyWave.WARNING_DURATION);
        rec.Bosses.Count.ShouldBe(2);
        rec.Bosses[1].Buff.HpMultiplier.ShouldBeGreaterThan(rec.Bosses[0].Buff.HpMultiplier);
        logic.Dispose();
    }

    [Test]
    public void BossOfTheStageCallsReinforcements()
    {
        using var repo = new BattleRepo();
        repo.SetStage(StageCatalog.Get(StageId.Graveyard));
        var rec = new Recorder();
        var logic = Create(repo, rec);
        // ボスがいない間の要求は無視する
        repo.RequestReinforcement(EnemyKind.Swarm);
        rec.Spawned.ShouldBeEmpty();

        Run(logic, EnemyWave.FIRST_BOSS_TIME + EnemyWave.WARNING_DURATION + 0.3f);
        rec.Bosses.ShouldHaveSingleItem().Kind.ShouldBe(BossKind.Summoner);
        rec.Spawned.Clear();
        repo.RequestReinforcement(EnemyKind.Kamikaze);
        rec.Spawned.ShouldNotBeEmpty();
        rec.Spawned.ShouldAllBe(s => s.Kind == EnemyKind.Kamikaze);
        logic.Dispose();
    }
}
