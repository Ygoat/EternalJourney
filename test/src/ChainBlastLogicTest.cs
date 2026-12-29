namespace EternalJourney.ChainBlast.State;

using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Weapon;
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

    [Test]
    public void RequestedBlastHasNoSource()
    {
        using var repo = new BattleRepo();
        var logic = new ChainBlastLogic();
        logic.Set<IBattleRepo>(repo);
        ChainBlastLogic.Output.Blast? blast = null;
        using var binding = logic.Bind();
        binding.OnOutput((in ChainBlastLogic.Output.Blast o) => blast = o);
        logic.Start<ChainBlastState.Listening>();

        repo.RequestBlast(new BlastRequest(new Vector2(10f, 20f), 60f, 4f));

        blast.ShouldBe(new ChainBlastLogic.Output.Blast(new Vector2(10f, 20f), 60f, 4f, DamageKind.Explosion, null));
        logic.Dispose();
    }
}
