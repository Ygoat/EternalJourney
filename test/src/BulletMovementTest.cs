namespace EternalJourney.Bullet.Strategies.Movement;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class BulletMovementTest : TestClass
{
    private const float DELTA = 1f / 60f;

    public BulletMovementTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 決まった秒数だけ飛ばし、止まった位置と、飛び終わったかを返す
    /// </summary>
    private static (Vector2 Position, bool Finished) Fly(IBulletMovementStrategy strategy, float seconds, float speed, Vector2? target = null)
    {
        Vector2 position = Vector2.Zero;
        Vector2 direction = Vector2.Right;
        for (float time = DELTA; time <= seconds; time += DELTA)
        {
            BulletStep step = strategy.Move(new BulletMotion(position, direction, speed, time, DELTA, Vector2.Zero, target));
            position += step.Delta;
            direction = step.Direction;
            if (step.Finished)
            {
                return (position, true);
            }
        }
        return (position, false);
    }

    [Test]
    public void HomingTurnsTowardTheTarget()
    {
        var target = new Vector2(100f, 200f);
        (Vector2 position, _) = Fly(new HomingBulletMovement(330f), 0.6f, 6f, target);
        position.DistanceTo(target).ShouldBeLessThan(40f);
        // 狙う敵がいなければ真っすぐ飛ぶ
        (position, _) = Fly(new HomingBulletMovement(330f), 0.5f, 6f);
        position.Y.ShouldBe(0f, 0.001f);
    }

    [Test]
    public void BoomerangComesBack()
    {
        var boomerang = new BoomerangBulletMovement(0.75f);
        (Vector2 far, bool finished) = Fly(boomerang, 0.75f, 9f);
        far.X.ShouldBeGreaterThan(180f);
        finished.ShouldBeFalse();
        (Vector2 back, finished) = Fly(boomerang, 4f, 9f);
        finished.ShouldBeTrue();
        back.Length().ShouldBeLessThan(BoomerangBulletMovement.CATCH_DISTANCE + 20f);
    }

    [Test]
    public void WaveSwaysAroundAStraightLine()
    {
        var wave = new WaveBulletMovement(55f, 0.7f);
        (Vector2 quarter, _) = Fly(wave, 0.175f + (DELTA / 2f), 6f);
        Mathf.Abs(quarter.Y).ShouldBe(55f, 3f);
        (Vector2 full, _) = Fly(wave, 0.7f + (DELTA / 2f), 6f);
        Mathf.Abs(full.Y).ShouldBeLessThan(8f);
        full.X.ShouldBe(6f * 42f, 8f);
    }

    [Test]
    public void MineSlowsToAStop()
    {
        var mine = new LinearBulletMovement(1f, 0f, 1f);
        (Vector2 one, _) = Fly(mine, 1.1f, 4f);
        (Vector2 two, _) = Fly(mine, 3f, 4f);
        one.X.ShouldBe(two.X, 0.01f);
        one.X.ShouldBeGreaterThan(80f);
    }
}
