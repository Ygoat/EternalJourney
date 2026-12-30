namespace EternalJourney.BattleEnding.State;

using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using Godot;
using Shouldly;

public class BattleEndingLogicTest : TestClass
{
    public BattleEndingLogicTest(Node testScene) : base(testScene) { }

    [Test]
    public void DarkensWhileSinkingThenEndsTheBattleOnce()
    {
        using var repo = new BattleRepo();
        int gameOver = 0;
        repo.GameOverOccurred += () => gameOver++;
        var logic = new BattleEndingLogic();
        logic.Set<IBattleRepo>(repo);
        float darkness = -1f;
        using var binding = logic.Bind();
        binding.OnOutput((in BattleEndingLogic.Output.DarknessChanged o) => darkness = o.Darkness);
        logic.Start<BattleEndingState.Watching>();

        logic.Input(new BattleEndingLogic.Input.Process(10f));
        darkness.ShouldBe(-1f);

        repo.SinkShip();
        logic.State.ShouldBeOfType<BattleEndingState.Sinking>();
        logic.Input(new BattleEndingLogic.Input.Process(BattleEndingLogic.DARKEN_START));
        darkness.ShouldBe(0f);
        gameOver.ShouldBe(0);
        logic.Input(new BattleEndingLogic.Input.Process(BattleEndingLogic.SINK_DURATION));
        darkness.ShouldBe(1f);
        gameOver.ShouldBe(1);
        logic.Input(new BattleEndingLogic.Input.Process(5f));
        gameOver.ShouldBe(1);
        logic.Dispose();
    }

    [Test]
    public void SunkShipCanNeitherResearchNorUseSp()
    {
        using var repo = new BattleRepo();
        repo.StartEngagement();
        repo.AddScrap(BattleRepo.INITIAL_RESEARCH_COST * 10);
        repo.AddEnergy(100f);
        repo.SinkShip();

        repo.Engaged.Value.ShouldBeFalse();
        repo.TryStartResearch().ShouldBeFalse();
        int activated = 0;
        repo.SPActivated += () => activated++;
        repo.ActivateSP();
        activated.ShouldBe(0);
    }
}
