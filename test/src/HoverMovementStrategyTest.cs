namespace EternalJourney.Enemy.Strategies.Movement;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class HoverMovementStrategyTest : TestClass
{
    public HoverMovementStrategyTest(Node testScene) : base(testScene) { }

    [Test]
    public void ApproachesThenSwaysSideways()
    {
        var strategy = new HoverMovementStrategy(hoverDistance: 100f, swaySpeed: 2f, swayFrequency: 1f);
        strategy.Initialize(new Vector2(0f, 500f));
        Vector2 down = new(0f, 1f);

        // 遠いうちは進む
        strategy.CalculateMovement(new Vector2(0f, 0f), down, 3f, 0f).ShouldBe(new Vector2(0f, 3f));

        // 近づいたら前後には動かず、横にだけ揺れる
        Vector2 sway = strategy.CalculateMovement(new Vector2(0f, 420f), down, 3f, 1f);
        sway.Y.ShouldBe(0f, 0.0001f);
        Vector2 later = strategy.CalculateMovement(new Vector2(0f, 420f), down, 3f, 2.5f);
        later.Y.ShouldBe(0f, 0.0001f);
        Mathf.Abs(later.X).ShouldBeGreaterThan(0f);

        // 一度止まったら、目標から離れても戻ってこない
        strategy.CalculateMovement(new Vector2(0f, 0f), down, 3f, 3f).Y.ShouldBe(0f, 0.0001f);
    }
}
