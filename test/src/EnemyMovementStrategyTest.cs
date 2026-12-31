namespace EternalJourney.Enemy.Strategies.Movement;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Enemy.Standard.State;
using Godot;
using Shouldly;

/// <summary>
/// 疾走機・渦巻機の動き（長い距離を動き続ける）
/// </summary>
public class EnemyMovementStrategyTest : TestClass
{
    private const float STEP = 1f / 60f;

    private static readonly Rect2 Screen = new(0f, 0f, 720f, 1280f);

    private static readonly Vector2 Center = new(360f, 640f);

    public EnemyMovementStrategyTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 動いた道のり（決めた秒数だけ動かし、位置を1フレームごとに確かめる）
    /// </summary>
    private static float Travel(IMovementStrategy strategy, ref Vector2 position, float speed, float from, float to, Action<Vector2>? check = null)
    {
        Vector2 direction = Center - position;
        float length = 0f;
        for (float t = from; t < to; t += STEP)
        {
            Vector2 move = strategy.CalculateMovement(position, direction, speed, t);
            position += move;
            length += move.Length();
            check?.Invoke(position);
        }
        return length;
    }

    [Test]
    public void ZigzagRunsFarButStaysOnCourse()
    {
        var strategy = new ZigzagMovementStrategy(0.9f, 62f);
        var position = new Vector2(360f, -80f);
        float left = 0f;
        float right = 0f;
        float travelled = Travel(strategy, ref position, 2.7f, 0f, 3.6f, at =>
        {
            left = Mathf.Min(left, at.X - 360f);
            right = Mathf.Max(right, at.X - 360f);
        });
        // 進んだ分の2倍以上を走り、左右には同じだけ振れる
        travelled.ShouldBeGreaterThan((position.Y + 80f) * 2f);
        position.Y.ShouldBeGreaterThan(150f);
        left.ShouldBe(-right, 6f);
        right.ShouldBeGreaterThan(40f);
    }

    [Test]
    public void SpiralCirclesTheShipThenLeaves()
    {
        foreach (Vector2 start in new[] { new Vector2(360f, -80f), new Vector2(-80f, 200f), new Vector2(800f, 1360f) })
        {
            var strategy = new SpiralMovementStrategy(0.7f, 0.16f, 24f);
            strategy.SetFormation(0, 1, Center);
            Vector2 position = start;
            float turned = 0f;
            float angle = (start - Center).Angle();
            Travel(strategy, ref position, 2.4f, 0f, 23f, at =>
            {
                StandardEnemyLogic.IsOutOfArea(Screen, at).ShouldBeFalse();
                float now = (at - Center).Angle();
                turned += Mathf.AngleDifference(angle, now);
                angle = now;
            });
            // 1周以上回りながら内側まで近づく（船体には入らない）
            Mathf.Abs(turned).ShouldBeGreaterThan(Mathf.Tau, start.ToString());
            Screen.HasPoint(position).ShouldBeTrue();
            ((position - Center) / new Vector2(320f, 580f)).Length().ShouldBe(0.7f, 0.05f);

            // 時間が来たら画面の外へ去る
            Travel(strategy, ref position, 2.4f, 24f, 60f);
            StandardEnemyLogic.IsOutOfArea(Screen, position).ShouldBeTrue();
        }
    }
}
