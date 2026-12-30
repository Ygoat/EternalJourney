namespace EternalJourney.Enemy.Strategies.Movement;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Ship;
using Godot;
using Shouldly;

public class SquadFormationTest : TestClass
{
    public SquadFormationTest(Node testScene) : base(testScene) { }

    private static readonly Vector2 Center = new(360f, 640f);

    [Test]
    public void TheShapeChangesButMembersNeverOverlapOrTouchTheHull()
    {
        var hull = new ShipHull(Center, 0f, new Vector2(162f, 188f), 64f);
        var depths = new HashSet<int>();
        for (float t = 0f; t < 30f; t += 0.1f)
        {
            Vector2[] slots = Enumerable.Range(0, SquadFormation.COUNT)
                .Select(i => SquadFormation.LeaderAt(Center, t) + SquadFormation.SlotAt(i, t)).ToArray();
            for (int i = 0; i < slots.Length; i++)
            {
                hull.Distance(slots[i]).ShouldBeGreaterThan(20f, $"{t} {i}");
                // 画面の上（スコアやメニュー）へ外れない
                slots[i].Y.ShouldBeGreaterThan(0f);
                slots.Where((_, j) => j != i).ShouldAllBe(other => other.DistanceTo(slots[i]) > 40f);
            }
            depths.Add(Mathf.Sign(Mathf.Round(slots[0].Y - slots[1].Y)));
        }
        // くさび形・横一列・逆くさび形
        depths.Count.ShouldBe(3);
    }

    [Test]
    public void MembersKeepTheirSlotsWhileMoving()
    {
        var members = Enumerable.Range(0, SquadFormation.COUNT).Select(i =>
        {
            var strategy = new SquadMovementStrategy();
            strategy.SetFormation(i, SquadFormation.COUNT, Center);
            strategy.Initialize(Center);
            return strategy;
        }).ToArray();
        Vector2[] at = Enumerable.Range(0, SquadFormation.COUNT).Select(i => new Vector2(600f, -40f * i)).ToArray();
        for (int frame = 0; frame < 1200; frame++)
        {
            float t = frame / 60f;
            for (int i = 0; i < at.Length; i++)
            {
                at[i] += members[i].CalculateMovement(at[i], Vector2.Down, 1.4f, t);
                if (frame > 400)
                {
                    at[i].DistanceTo(SquadFormation.LeaderAt(Center, t) + SquadFormation.SlotAt(i, t)).ShouldBeLessThan(8f);
                }
            }
        }
    }

    [Test]
    public void FragmentsScatterThenHeadForTheShip()
    {
        var headings = new List<Vector2>();
        for (int i = 0; i < 3; i++)
        {
            var strategy = new ScatterMovementStrategy();
            strategy.SetFormation(i, 3, Center);
            strategy.Initialize(Center);
            headings.Add(strategy.CalculateMovement(Vector2.Zero, Vector2.Down, 2f, 0f).Normalized());
            Vector2 later = strategy.CalculateMovement(Vector2.Zero, Vector2.Down, 2f, 1f);
            later.ShouldBe(Vector2.Zero.DirectionTo(Center) * 2f);
        }
        // 3方向に散る
        headings.Aggregate(Vector2.Zero, (sum, dir) => sum + dir).Length().ShouldBe(0f, 0.001f);
    }
}
