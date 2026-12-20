namespace EternalJourney.Enemy.Column;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class ColumnMathTest : TestClass
{
    public ColumnMathTest(Node testScene) : base(testScene) { }

    [Test]
    public void TrainMembersAgreeOnLineCenter()
    {
        // 先頭の角度 1.0、各機は 0.2 ずつ遅れて回っている（4機・時計回り）
        float gap = 0.2f;
        for (int i = 0; i < 4; i++)
        {
            float own = 1f - i * gap;
            ColumnMath.LineCenterAngle(own, i, 4, gap, 1f).ShouldBe(1f - 1.5f * gap, 0.0001f);
        }
    }

    [Test]
    public void LineSlotsAreEvenlySpacedAndFaceTheCenter()
    {
        Vector2 center = new(100f, 100f);
        Vector2[] slots = new Vector2[3];
        for (int i = 0; i < 3; i++)
        {
            slots[i] = ColumnMath.LineSlot(center, 200f, 0f, i, 3, 50f, 1f);
        }
        // 角度 0 なら中心の右 200px に縦一列（中央が真ん中）
        slots[1].ShouldBe(new Vector2(300f, 100f));
        slots[0].DistanceTo(slots[1]).ShouldBe(50f, 0.001f);
        slots[2].DistanceTo(slots[1]).ShouldBe(50f, 0.001f);
        slots[0].X.ShouldBe(300f, 0.001f);
        // 先頭は進む向き（角度が増える向き = +Y）の側
        slots[0].Y.ShouldBeGreaterThan(slots[2].Y);
    }

    [Test]
    public void StepTowardDoesNotOvershoot()
    {
        ColumnMath.StepToward(Vector2.Zero, new Vector2(10f, 0f), 100f, 1f).ShouldBe(new Vector2(10f, 0f));
        ColumnMath.StepToward(Vector2.Zero, new Vector2(100f, 0f), 10f, 1f).ShouldBe(new Vector2(10f, 0f));
    }
}
