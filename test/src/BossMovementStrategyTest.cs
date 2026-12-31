namespace EternalJourney.Enemy.Strategies.Movement;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Ship;
using Godot;
using Shouldly;

public class BossMovementStrategyTest : TestClass
{
    public BossMovementStrategyTest(Node testScene) : base(testScene) { }

    private static readonly Vector2 Center = new(357f, 637f);

    private static readonly ShipHull Hull = new(Center, 0f, new Vector2(162f, 188f), 60f);

    private static readonly BossManeuver[] Every = Enum.GetValues<BossManeuver>();

    /// <summary>
    /// 決めた時間だけ動かして、毎フレームの位置と身のこなしを集める
    /// </summary>
    private static List<(Vector2 Position, BossManeuver Maneuver)> Run(
        BossManeuver[] maneuvers, int seed, float speed = BossMovementStrategy.BASE_SPEED, int seconds = 120)
    {
        var strategy = new BossMovementStrategy(maneuvers, 262f, 350f, 306f, 2.4f, new Random(seed));
        strategy.SetFormation(0, 1, Center);
        strategy.Initialize(Center);
        var position = new Vector2(360f, -130f);
        var track = new List<(Vector2, BossManeuver)>();
        for (int i = 1; i <= seconds * 60; i++)
        {
            position += strategy.CalculateMovement(position, Vector2.Down, speed, i / 60f);
            track.Add((position, strategy.Current));
        }
        return track;
    }

    [Test]
    public void NeverCrossesTheHullNorLeavesTheScreen()
    {
        for (int seed = 0; seed < 8; seed++)
        {
            foreach ((Vector2 position, _) in Run(Every, seed, speed: seed < 4 ? 1.3f : 2.2f).Skip(6 * 60))
            {
                Hull.Distance(position).ShouldBeGreaterThan(75f, $"{seed}: {position}");
                position.X.ShouldBeInRange(60f, 660f, $"{seed}: {position}");
                position.Y.ShouldBeInRange(240f, 972f, $"{seed}: {position}");
            }
        }
    }

    [Test]
    public void VisitsTheCornersTheSidesAndTheRear()
    {
        Vector2[] stops = Enumerable.Range(0, 4)
            .SelectMany(seed => Run(Every, seed)).Select(step => step.Position - Center).ToArray();
        foreach (Vector2 corner in new Vector2[] { new(1f, 1f), new(1f, -1f), new(-1f, 1f), new(-1f, -1f) })
        {
            stops.ShouldContain(stop => stop.X * corner.X > 190f && stop.Y * corner.Y > 220f, $"{corner}");
        }
        stops.ShouldContain(stop => Mathf.Abs(stop.X) < 30f && stop.Y > 280f);
        stops.ShouldContain(stop => stop.X > 240f && Mathf.Abs(stop.Y) < 40f);
        stops.ShouldContain(stop => stop.X < -240f && Mathf.Abs(stop.Y) < 40f);
    }

    [Test]
    public void SpeedHasHighsAndLows()
    {
        List<(Vector2 Position, BossManeuver Maneuver)> track = Run(Every, 3);
        float[] steps = track.Zip(track.Skip(1), (a, b) => a.Position.DistanceTo(b.Position)).ToArray();
        // 一気に回り込むときと、構えてゆっくり揺れているときがある
        steps.Max().ShouldBeGreaterThan(9f);
        steps.Count(step => step < 1.5f).ShouldBeGreaterThan(steps.Length / 4);
        // 瞬間移動はしない
        steps.Max().ShouldBeLessThan(19f);
    }

    [Test]
    public void DoesNotRepeatTheSameManeuver()
    {
        List<(Vector2 Position, BossManeuver Maneuver)> track = Run(Every, 5, seconds: 300);
        var used = track.Select(step => step.Maneuver).Distinct().ToArray();
        used.Length.ShouldBe(Every.Length);
    }

    [Test]
    public void DashGoesBehindTheShipQuickly()
    {
        List<(Vector2 Position, BossManeuver Maneuver)> track = Run(new[] { BossManeuver.Behind, BossManeuver.Front }, 1);
        int start = track.FindIndex(step => step.Maneuver == BossManeuver.Behind);
        start.ShouldBeGreaterThan(0);
        int behind = track.FindIndex(start, step => step.Position.Y > Center.Y + 285f);
        // 身構えも含めて3秒以内に後ろへ着く
        (behind - start).ShouldBeInRange(60, 180);
    }

    [Test]
    public void ComesBackToTheStartAfterReset()
    {
        var strategy = new BossMovementStrategy(Every, 262f, 350f, 306f, 2.4f, new Random(1));
        strategy.SetFormation(0, 1, Center);
        strategy.Initialize(Center);
        for (int i = 1; i < 1200; i++)
        {
            strategy.CalculateMovement(new Vector2(360f, 300f), Vector2.Down, 1.3f, i / 60f);
        }
        strategy.Reset();
        strategy.Initialize(Center);
        strategy.CalculateMovement(new Vector2(360f, -130f), Vector2.Down, 1.3f, 0.016f).Y.ShouldBeInRange(0f, 6f);
        strategy.Current.ShouldBe(BossManeuver.Front);
    }
}
