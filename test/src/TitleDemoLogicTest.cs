namespace EternalJourney.TitleDemo.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class TitleDemoLogicTest : TestClass
{
    public TitleDemoLogicTest(Node testScene) : base(testScene) { }

    private static readonly TitleDemoLogic.Settings Settings = new(
        new Vector2(720f, 1280f),
        new Vector2(360f, 1500f),
        new Vector2(360f, 660f),
        new[] { new Vector2(120f, 430f), new Vector2(600f, 460f), new Vector2(140f, 860f), new Vector2(580f, 840f) },
        EnemyVariants: 3,
        MaxEnemies: 3,
        EnemyHp: 2,
        SpawnInterval: 1f);

    private static readonly int[] BothTurrets = { 0, 1 };

    private sealed class Recorder
    {
        public readonly List<TitleDemoLogic.Output.SpawnEnemy> Spawned = new();
        public readonly List<int> ShipShots = new();
        public readonly List<int> EnemyShots = new();
        public readonly List<int> Destroyed = new();
        public int ShipEntered;
    }

    private static TitleDemoLogic Create(Recorder rec)
    {
        var logic = new TitleDemoLogic();
        logic.Set(Settings);
        logic.Set(new Random(3));
        var binding = logic.Bind();
        binding
            .OnOutput((in TitleDemoLogic.Output.ShipEnter _) => rec.ShipEntered++)
            .OnOutput((in TitleDemoLogic.Output.SpawnEnemy o) => rec.Spawned.Add(o))
            .OnOutput((in TitleDemoLogic.Output.ShipFire o) => rec.ShipShots.Add(o.TargetId))
            .OnOutput((in TitleDemoLogic.Output.EnemyFire o) => rec.EnemyShots.Add(o.Id))
            .OnOutput((in TitleDemoLogic.Output.DestroyEnemy o) => rec.Destroyed.Add(o.Id));
        logic.Start<TitleDemoState.Idle>();
        return logic;
    }

    private static void Run(TitleDemoLogic logic, float seconds, float step = 0.1f)
    {
        for (float t = 0f; t < seconds; t += step)
        {
            logic.Input(new TitleDemoLogic.Input.Tick(step));
        }
    }

    [Test]
    public void EnemiesAppearOnlyAfterShipArrives()
    {
        var rec = new Recorder();
        var logic = Create(rec);

        logic.Input(new TitleDemoLogic.Input.Begin());
        Run(logic, 3f);
        rec.ShipEntered.ShouldBe(1);
        rec.Spawned.ShouldBeEmpty();

        logic.Input(new TitleDemoLogic.Input.ShipArrived());
        Run(logic, 0.2f);
        rec.Spawned.Count.ShouldBe(1);
        logic.Dispose();
    }

    [Test]
    public void EnemyCountIsCappedAndSlotsDoNotOverlap()
    {
        var rec = new Recorder();
        var logic = Create(rec);
        logic.Input(new TitleDemoLogic.Input.Begin());
        logic.Input(new TitleDemoLogic.Input.ShipArrived());

        Run(logic, 10f);

        rec.Spawned.Count.ShouldBe(Settings.MaxEnemies);
        rec.Spawned.Select(s => s.To).Distinct().Count().ShouldBe(Settings.MaxEnemies);
        // 画面外から出てくる
        rec.Spawned.ShouldAllBe(s => s.From.X < 0f || s.From.X > Settings.ScreenSize.X || s.From.Y < 0f);
        logic.Dispose();
    }

    [Test]
    public void ArrivedEnemiesExchangeFireAndDieAfterEnoughHits()
    {
        var rec = new Recorder();
        var logic = Create(rec);
        logic.Input(new TitleDemoLogic.Input.Begin());
        logic.Input(new TitleDemoLogic.Input.ShipArrived());
        Run(logic, 0.2f);
        int id = rec.Spawned[0].Id;

        // 着く前は撃ち合わない
        rec.ShipShots.ShouldBeEmpty();
        logic.Input(new TitleDemoLogic.Input.EnemyArrived(id));
        Run(logic, 3f);
        rec.ShipShots.ShouldContain(id);
        rec.EnemyShots.ShouldContain(id);

        logic.Input(new TitleDemoLogic.Input.EnemyHit(id));
        rec.Destroyed.ShouldBeEmpty();
        logic.Input(new TitleDemoLogic.Input.EnemyHit(id));
        rec.Destroyed.ShouldBe(new[] { id });
        // 倒した後の命中は無視する
        logic.Input(new TitleDemoLogic.Input.EnemyHit(id));
        rec.Destroyed.Count.ShouldBe(1);
        logic.Dispose();
    }

    [Test]
    public void StopClearsAndCanRestart()
    {
        var rec = new Recorder();
        var logic = Create(rec);
        int cleared = 0;
        using var binding = logic.Bind();
        binding.OnOutput((in TitleDemoLogic.Output.Cleared _) => cleared++);
        logic.Input(new TitleDemoLogic.Input.Begin());
        logic.Input(new TitleDemoLogic.Input.ShipArrived());
        Run(logic, 3f);

        logic.Input(new TitleDemoLogic.Input.Stop());
        cleared.ShouldBe(1);
        logic.State.ShouldBeOfType<TitleDemoState.Idle>();

        logic.Input(new TitleDemoLogic.Input.Begin());
        rec.ShipEntered.ShouldBe(2);
        logic.Dispose();
    }

    [Test]
    public void TurretsTakeTurnsAndAimAtNearestEnemy()
    {
        // 左の敵と右の敵が1体ずつ。左の砲台は左の敵、右の砲台は右の敵を撃つ
        var settings = Settings with
        {
            Slots = new[] { new Vector2(100f, 660f), new Vector2(620f, 660f) },
            MaxEnemies = 2,
            ShipFireInterval = 0.1f,
            Turrets = new[] { new Vector2(-50f, 0f), new Vector2(50f, 0f) },
        };
        var logic = new TitleDemoLogic();
        logic.Set(settings);
        logic.Set(new Random(5));
        var spawned = new List<TitleDemoLogic.Output.SpawnEnemy>();
        var shots = new List<TitleDemoLogic.Output.ShipFire>();
        using var binding = logic.Bind();
        binding
            .OnOutput((in TitleDemoLogic.Output.SpawnEnemy o) => spawned.Add(o))
            .OnOutput((in TitleDemoLogic.Output.ShipFire o) => shots.Add(o));
        logic.Start<TitleDemoState.Idle>();
        logic.Input(new TitleDemoLogic.Input.Begin());
        logic.Input(new TitleDemoLogic.Input.ShipArrived());
        Run(logic, 2.5f);
        spawned.Count.ShouldBe(2);
        foreach (TitleDemoLogic.Output.SpawnEnemy enemy in spawned)
        {
            logic.Input(new TitleDemoLogic.Input.EnemyArrived(enemy.Id));
        }
        shots.Clear();

        Run(logic, 1f);

        shots.Select(s => s.Turret).Distinct().OrderBy(t => t).ShouldBe(BothTurrets);
        int leftId = spawned.Single(e => e.To.X < 360f).Id;
        int rightId = spawned.Single(e => e.To.X > 360f).Id;
        shots.Where(s => s.Turret == 0).ShouldAllBe(s => s.TargetId == leftId);
        shots.Where(s => s.Turret == 1).ShouldAllBe(s => s.TargetId == rightId);
        logic.Dispose();
    }
}
