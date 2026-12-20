namespace EternalJourney.Enemy.Standard.State;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class StandardEnemyAreaTest : TestClass
{
    public StandardEnemyAreaTest(Node testScene) : base(testScene) { }

    private static readonly Rect2 Area = new(0f, 0f, 720f, 1280f);

    [Test]
    public void EdgeAndSpawnPositionsAreStillInside()
    {
        // 画面の縁（揺れで出入りする位置）やボスの出現位置（画面の上 110px）では片付けない
        StandardEnemyLogic.IsOutOfArea(Area, new Vector2(360f, -5f)).ShouldBeFalse();
        StandardEnemyLogic.IsOutOfArea(Area, new Vector2(360f, -110f)).ShouldBeFalse();
        StandardEnemyLogic.IsOutOfArea(Area, new Vector2(-30f, 1310f)).ShouldBeFalse();
    }

    [Test]
    public void FarFromTheScreenIsOutside()
    {
        float far = StandardEnemyLogic.OUT_OF_AREA_MARGIN + 1f;
        StandardEnemyLogic.IsOutOfArea(Area, new Vector2(360f, -far)).ShouldBeTrue();
        StandardEnemyLogic.IsOutOfArea(Area, new Vector2(720f + far, 640f)).ShouldBeTrue();
        StandardEnemyLogic.IsOutOfArea(Area, new Vector2(360f, 1280f + far)).ShouldBeTrue();
    }
}
