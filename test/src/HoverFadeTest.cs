namespace EternalJourney.Common.Effects;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class HoverFadeTest : TestClass
{
    public HoverFadeTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 普段は半透明で、マウスが近づくとはっきり見える
    /// </summary>
    [Test]
    public void BecomesOpaqueOnlyWhileTheMouseIsNear()
    {
        var target = new Control { Position = new Vector2(100f, 100f), Size = new Vector2(50f, 50f) };
        var fade = new HoverFade();
        target.AddChild(fade);
        TestScene.AddChild(target);

        // 始まるまでは、はっきり見せておく
        fade._Process(1.0);
        target.Modulate.A.ShouldBe(1f);
        fade.SetActive(true);
        fade._Process(1.0);
        target.Modulate.A.ShouldBe(fade.IdleAlpha);

        fade._Input(new InputEventMouseMotion { Position = new Vector2(100f - fade.Reach + 1f, 120f) });
        fade._Process(1.0);
        target.Modulate.A.ShouldBe(1f);
        fade._Input(new InputEventMouseMotion { Position = new Vector2(100f - fade.Reach - 1f, 120f) });
        fade._Process(1.0);
        target.Modulate.A.ShouldBe(fade.IdleAlpha);

        // ウィンドウの外へ出たら、最後の位置が近くても半透明に戻す
        fade._Input(new InputEventMouseMotion { Position = new Vector2(120f, 120f) });
        fade._Notification((int)Node.NotificationWMMouseExit);
        fade._Process(1.0);
        target.Modulate.A.ShouldBe(fade.IdleAlpha);

        target.QueueFree();
    }
}
