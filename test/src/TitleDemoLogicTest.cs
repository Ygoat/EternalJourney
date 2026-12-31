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

    /// <summary>
    /// 横に留まる敵だけを出す設定
    /// </summary>
    private static readonly TitleDemoLogic.Settings NoFlyers = Settings with { MaxFlyers = 0, RaidStay = 1000f };

    private static readonly int[] BothTurrets = { 0, 1 };

    private sealed class Recorder
    {
        public readonly List<TitleDemoLogic.Output.SpawnEnemy> Spawned = new();
        public readonly List<int> ShipShots = new();
        public readonly List<int> EnemyShots = new();
        public readonly List<int> Destroyed = new();
        public int ShipEntered;
    }

    private static TitleDemoLogic Create(Recorder rec, TitleDemoLogic.Settings? settings = null)
    {
        var logic = new TitleDemoLogic();
        logic.Set(settings ?? NoFlyers);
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
        Run(logic, 4f);
        rec.Spawned.Count.ShouldBeGreaterThan(0);
        logic.Dispose();
    }

    [Test]
    public void EnemyCountIsCappedAndSlotsDoNotOverlap()
    {
        var rec = new Recorder();
        var logic = Create(rec);
        logic.Input(new TitleDemoLogic.Input.Begin());
        logic.Input(new TitleDemoLogic.Input.ShipArrived());

        Run(logic, 30f);

        rec.Spawned.Count.ShouldBe(Settings.MaxEnemies);
        rec.Spawned.Select(s => s.To).Distinct().Count().ShouldBe(Settings.MaxEnemies);
        // 左右の画面外から出てくる
        rec.Spawned.ShouldAllBe(s => s.From.X < 0f || s.From.X > Settings.ScreenSize.X);
        logic.Dispose();
    }

    [Test]
    public void ArrivedEnemiesExchangeFireAndDieAfterEnoughHits()
    {
        var rec = new Recorder();
        var logic = Create(rec);
        logic.Input(new TitleDemoLogic.Input.Begin());
        logic.Input(new TitleDemoLogic.Input.ShipArrived());
        while (rec.Spawned.Count == 0)
        {
            Run(logic, 1f);
        }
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
        var settings = NoFlyers with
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
        Run(logic, 30f);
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

    /// <summary>
    /// 留まる・引き上げる・撃ちながら通る・通り過ぎる敵が混ざり、どれも自機の前後には来ない
    /// </summary>
    [Test]
    public void EnemiesUseOnlyTheSidesAndVaryTheirMoves()
    {
        var rec = new Recorder();
        TitleDemoLogic logic = Create(rec, Settings with { MaxEnemies = 6, SpawnInterval = 0.4f });
        var flights = new List<TitleDemoLogic.Output.FlyBy>();
        var retreats = new List<TitleDemoLogic.Output.Retreat>();
        logic.Bind()
            .OnOutput((in TitleDemoLogic.Output.FlyBy o) => flights.Add(o))
            .OnOutput((in TitleDemoLogic.Output.Retreat o) => retreats.Add(o));
        logic.Input(new TitleDemoLogic.Input.Begin());
        logic.Input(new TitleDemoLogic.Input.ShipArrived());
        var arrived = new HashSet<int>();
        var left = new HashSet<int>();
        for (int i = 0; i < 600; i++)
        {
            Run(logic, 0.1f);
            foreach (int id in rec.Spawned.Select(s => s.Id).Where(arrived.Add).ToArray())
            {
                logic.Input(new TitleDemoLogic.Input.EnemyArrived(id));
            }
            foreach (int id in retreats.Select(r => r.Id).Concat(flights.SkipLast(3).Select(f => f.Id)).Where(left.Add).ToArray())
            {
                logic.Input(new TitleDemoLogic.Input.EnemyLeft(id));
            }
        }

        flights.ShouldContain(flight => flight.FacesShip);
        flights.ShouldContain(flight => !flight.FacesShip);
        retreats.ShouldNotBeEmpty();
        // 船の幅（左右に 100px）より内側へは入らず、来た側へ抜ける
        float center = Settings.ShipHome.X;
        foreach (TitleDemoLogic.Output.FlyBy flight in flights)
        {
            flight.From.X.ShouldBe(flight.To.X);
            for (float t = 0f; t <= 1f; t += 0.05f)
            {
                Math.Abs(TitleDemoLogic.PointOn(flight.From, flight.Via, flight.To, t).X - center).ShouldBeGreaterThan(130f);
            }
        }
        retreats.ShouldAllBe(r => r.To.X < 0f || r.To.X > Settings.ScreenSize.X);
        // 通り過ぎるだけの敵は撃たない
        int[] passers = flights.Where(flight => !flight.FacesShip).Select(flight => flight.Id).ToArray();
        rec.EnemyShots.ShouldNotContain(id => passers.Contains(id));
        logic.Dispose();
    }

    /// <summary>
    /// 戦闘中に出発すると、0.3秒後に一掃し、その0.5秒後に飛び去る
    /// </summary>
    [Test]
    public void DepartingSweepsTheEnemiesThenLeaves()
    {
        var rec = new Recorder();
        TitleDemoLogic logic = Create(rec);
        var steps = new List<string>();
        logic.Bind()
            .OnOutput((in TitleDemoLogic.Output.Blast _) => steps.Add("Blast"))
            .OnOutput((in TitleDemoLogic.Output.ShipLeave o) => steps.Add(o.To.Y < 0f ? "Up" : "Down"))
            .OnOutput((in TitleDemoLogic.Output.Departed _) => steps.Add("Departed"));
        logic.Input(new TitleDemoLogic.Input.Begin());
        logic.Input(new TitleDemoLogic.Input.ShipArrived());
        Run(logic, 3f);
        int spawned = rec.Spawned.Count;

        logic.Input(new TitleDemoLogic.Input.Depart());
        Run(logic, 0.25f, 0.05f);
        steps.ShouldBeEmpty();
        Run(logic, 0.1f, 0.05f);
        steps.ShouldBe(new[] { "Blast" });
        Run(logic, 0.4f, 0.05f);
        steps.Count.ShouldBe(1);
        Run(logic, 0.15f, 0.05f);
        steps.ShouldBe(new[] { "Blast", "Up" });

        logic.Input(new TitleDemoLogic.Input.ShipGone());
        steps[^1].ShouldBe("Departed");
        // 出発してからは、もう敵を出さない
        Run(logic, 5f);
        rec.Spawned.Count.ShouldBe(spawned);
        logic.Input(new TitleDemoLogic.Input.Stop());
        logic.State.ShouldBeOfType<TitleDemoState.Idle>();
        logic.Dispose();
    }

    /// <summary>
    /// 自機が出そろう前に出発したら、一掃せずにそのまま飛び去る
    /// </summary>
    [Test]
    public void DepartingEarlySkipsTheBlast()
    {
        var logic = Create(new Recorder());
        int placed = 0, blasts = 0, left = 0;
        logic.Bind()
            .OnOutput((in TitleDemoLogic.Output.PlaceShip o) => placed += o.At == Settings.ShipFrom ? 1 : 0)
            .OnOutput((in TitleDemoLogic.Output.Blast _) => blasts++)
            .OnOutput((in TitleDemoLogic.Output.ShipLeave _) => left++);

        logic.Input(new TitleDemoLogic.Input.Depart());
        (placed, left).ShouldBe((1, 1));
        logic.Input(new TitleDemoLogic.Input.Stop());

        logic.Input(new TitleDemoLogic.Input.Begin());
        logic.Input(new TitleDemoLogic.Input.Depart());
        // 登場の途中なら、今いる位置から飛び去る
        (placed, left).ShouldBe((1, 2));
        blasts.ShouldBe(0);
        logic.Dispose();
    }
}
