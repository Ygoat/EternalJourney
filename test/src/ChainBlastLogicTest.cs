namespace EternalJourney.ChainBlast.State;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class ChainBlastLogicTest : TestClass
{
    public ChainBlastLogicTest(Node testScene) : base(testScene) { }

    [Test]
    public void DamageFallsOffTowardTheEdgeAndStopsOutside()
    {
        ChainBlastLogic.DamageAt(10f, 100f, 0f).ShouldBe(10f, 0.0001f);
        ChainBlastLogic.DamageAt(10f, 100f, 100f).ShouldBe(10f * ChainBlastLogic.EDGE_RATIO, 0.0001f);
        ChainBlastLogic.DamageAt(10f, 100f, 50f).ShouldBeGreaterThan(ChainBlastLogic.DamageAt(10f, 100f, 80f));
        ChainBlastLogic.DamageAt(10f, 100f, 100.1f).ShouldBe(0f);
        ChainBlastLogic.DamageAt(10f, 0f, 0f).ShouldBe(0f);
    }
}
