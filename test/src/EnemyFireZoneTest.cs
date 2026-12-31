namespace EternalJourney.Enemy.Base;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

/// <summary>
/// 敵が撃ち始める場所
/// </summary>
public class EnemyFireZoneTest : TestClass
{
    private static readonly Rect2 Screen = new(0f, 0f, 720f, 1280f);

    public EnemyFireZoneTest(Node testScene) : base(testScene) { }

    [Test]
    public void FiresOnceTheWholeBodyIsOnScreen()
    {
        EnemyFireZone.Contains(false, Screen, new Vector2(360f, -10f), 30f).ShouldBeFalse();
        EnemyFireZone.Contains(false, Screen, new Vector2(360f, 25f), 30f).ShouldBeFalse();
        EnemyFireZone.Contains(false, Screen, new Vector2(360f, 31f), 30f).ShouldBeTrue();
        EnemyFireZone.Contains(false, Screen, new Vector2(700f, 600f), 30f).ShouldBeFalse();
    }

    /// <summary>
    /// 撃ち始めたら、画面の端に少し掛かっても撃つのをやめない
    /// </summary>
    [Test]
    public void KeepsFiringUntilItLeaves()
    {
        EnemyFireZone.Contains(true, Screen, new Vector2(700f, 600f), 30f).ShouldBeTrue();
        EnemyFireZone.Contains(true, Screen, new Vector2(725f, 600f), 30f).ShouldBeFalse();
    }
}
