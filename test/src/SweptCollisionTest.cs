namespace EternalJourney.Bullet.Standard;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class SweptCollisionTest : TestClass
{
    public SweptCollisionTest(Node testScene) : base(testScene) { }

    [Test]
    public void CircleStretchesBackwardByStep()
    {
        var node = new CollisionShape2D { Shape = new CircleShape2D { Radius = 6f } };
        var swept = new SweptCollision(node);

        swept.Update(30f);

        var capsule = node.Shape.ShouldBeOfType<CapsuleShape2D>();
        capsule.Height.ShouldBe(42f, 0.001f);
        // 前のフレームの位置（後ろ）から今の位置までを覆う
        node.Position.ShouldBe(new Vector2(-15f, 0f));

        swept.Update(0f);
        capsule.Height.ShouldBe(12f, 0.001f);
        node.Position.ShouldBe(Vector2.Zero);
        node.Free();
    }

    [Test]
    public void RectangleIsCopiedAndStretched()
    {
        var shared = new RectangleShape2D { Size = new Vector2(10f, 8f) };
        var node = new CollisionShape2D { Shape = shared, Position = new Vector2(2f, 0f) };
        var swept = new SweptCollision(node);

        swept.Update(20f);

        node.Shape.ShouldNotBeSameAs(shared);
        ((RectangleShape2D)node.Shape).Size.ShouldBe(new Vector2(30f, 8f));
        // 共有のリソースは書き換えない
        shared.Size.ShouldBe(new Vector2(10f, 8f));
        node.Position.ShouldBe(new Vector2(-8f, 0f));
        node.Free();
    }
}
