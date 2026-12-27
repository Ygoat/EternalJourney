namespace EternalJourney.Bullet.Standard.State;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class BulletLogicAreaTest : TestClass
{
    public BulletLogicAreaTest(Node testScene) : base(testScene) { }

    [Test]
    public void OnlyBulletsFarFromScreenAreOutOfArea()
    {
        var area = new Rect2(0f, 0f, 720f, 1280f);
        BulletLogic.IsOutOfArea(area, new Vector2(360f, 640f)).ShouldBeFalse();
        // 画面外に出現した敵が撃った直後の弾は残す
        BulletLogic.IsOutOfArea(area, new Vector2(-200f, 640f)).ShouldBeFalse();
        BulletLogic.IsOutOfArea(area, new Vector2(-BulletLogic.OUT_OF_AREA_MARGIN - 1f, 640f)).ShouldBeTrue();
        BulletLogic.IsOutOfArea(area, new Vector2(360f, 5000f)).ShouldBeTrue();
    }
}
