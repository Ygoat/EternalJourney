namespace EternalJourney.Enemy.Strategies.Movement;

using Chickensoft.GoDotTest;
using EternalJourney.Ship;
using Godot;
using Shouldly;

public class HullAvoidanceTest : TestClass
{
    public HullAvoidanceTest(Node testScene) : base(testScene) { }

    private static readonly ShipHull HULL = new(new Vector2(357f, 637f), 0f, new Vector2(162f, 188f), 64f);

    [Test]
    public void DistanceAndOutwardFollowTheOutline()
    {
        HULL.Distance(HULL.Center + new Vector2(0f, -200f)).ShouldBe(12f, 0.01f);
        HULL.Distance(HULL.Center + new Vector2(200f, 0f)).ShouldBe(38f, 0.01f);
        HULL.Distance(HULL.Center).ShouldBeLessThan(0f);
        HULL.Outward(HULL.Center + new Vector2(-300f, 10f)).ShouldBe(Vector2.Left);
        Vector2 corner = HULL.Outward(HULL.Center + new Vector2(300f, 300f));
        corner.X.ShouldBeGreaterThan(0.5f);
        corner.Y.ShouldBeGreaterThan(0.5f);

        // 船が傾いたら、輪郭も一緒に傾く
        ShipHull tilted = HULL with { Rotation = Mathf.Pi / 2f };
        tilted.Distance(HULL.Center + new Vector2(200f, 0f)).ShouldBe(12f, 0.01f);
    }

    [Test]
    public void ShotsStopAtTheOutline()
    {
        for (int i = 0; i < 24; i++)
        {
            Vector2 from = HULL.Center + Vector2.Right.Rotated(Mathf.Tau * i / 24f) * 500f;
            Vector2 at = HULL.EntryPoint(from, HULL.Center + new Vector2(60f, -40f));
            HULL.Distance(at).ShouldBe(0f, 0.6f);
        }
        // 船をかすめもしないなら、狙った位置のまま
        HULL.EntryPoint(Vector2.Zero, new Vector2(700f, 0f)).ShouldBe(new Vector2(700f, 0f));
    }

    [Test]
    public void EnemiesFromEveryDirectionGoAroundTheHullAndLeave()
    {
        const float BODY = 28f;
        // 遅い敵でも、止まらずに回り込んで離れるまでのフレーム数の上限
        const int LIMIT = 2000;
        for (int i = 0; i < 72; i++)
        {
            Vector2 position = HULL.Center + Vector2.Right.Rotated(Mathf.Tau * i / 72f) * 700f;
            // 船の中央・端・隅を狙って真っすぐ来る
            foreach (Vector2 aim in new[] { Vector2.Zero, new Vector2(84f, -146f), new Vector2(-98f, 0f) })
            {
                Vector2 at = position;
                Vector2 move = at.DirectionTo(HULL.Center + aim) * 1.5f;
                int frames = 0;
                while (at.DistanceTo(HULL.Center) < 720f && frames < LIMIT)
                {
                    // 船は揺れながら傾いている
                    ShipHull hull = HULL with { Rotation = 0.04f * Mathf.Sin(frames * 0.02f) };
                    at += HullAvoidance.Steer(hull, at, move, BODY);
                    hull.Distance(at).ShouldBeGreaterThan(BODY - 3f, $"{i} {aim} {at}");
                    frames++;
                }
                // 船に張り付いて止まらず、通り抜けていく
                frames.ShouldBeLessThan(LIMIT, $"{i} {aim} {at}");
            }
        }
    }

    [Test]
    public void SteerDoesNotStallAndIgnoresFarEnemies()
    {
        var move = new Vector2(0f, 2f);
        HullAvoidance.Steer(HULL, HULL.Center + new Vector2(0f, -600f), move, 28f).ShouldBe(move);
        HullAvoidance.Steer(HULL, HULL.Center + new Vector2(20f, -250f), move, 28f).Length().ShouldBeInRange(2f, 2.8f);
        // 止まっている敵は動かさない
        HullAvoidance.Steer(HULL, HULL.Center + new Vector2(20f, -250f), Vector2.Zero, 28f).ShouldBe(Vector2.Zero);
    }

    [Test]
    public void BossIsBlockedWithoutBeingPushedSideways()
    {
        Vector2 at = HULL.Center + new Vector2(30f, -188f - 80f);
        HullAvoidance.Block(HULL, at, new Vector2(0f, 3f), 80f).ShouldBe(Vector2.Zero);
        HullAvoidance.Block(HULL, at, new Vector2(1.4f, 0f), 80f).ShouldBe(new Vector2(1.4f, 0f));
        // 船が揺れて重なったら、離れる向きに押し出される
        HullAvoidance.Block(HULL, at + new Vector2(0f, 10f), Vector2.Zero, 80f).Y.ShouldBeLessThan(0f);
    }
}
