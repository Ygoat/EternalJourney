namespace EternalJourney.TitleDemo;

using System;
using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class DemoSwayTest : TestClass
{
    public DemoSwayTest(Node testScene) : base(testScene) { }

    [Test]
    public void StartsFromTheArrivalPointWithoutJumping()
    {
        const float FRAME = 1f / 60f;
        for (int id = 0; id < 12; id++)
        {
            float phase = id * 1.3f;
            foreach (Func<float, Vector2> sway in new Func<float, Vector2>[] { DemoSway.Ship, t => DemoSway.Enemy(t, phase) })
            {
                sway(0f).ShouldBe(Vector2.Zero);
                // 最初の1フレームはほとんど動かず、その後も1フレームに1px以上は飛ばない
                sway(FRAME).Length().ShouldBeLessThan(0.05f);
                for (float t = 0f; t < 10f; t += FRAME)
                {
                    sway(t).DistanceTo(sway(t + FRAME)).ShouldBeLessThan(1f);
                }
            }
        }
        DemoSway.Weight(DemoSway.EASE_IN).ShouldBe(1f);
    }
}
