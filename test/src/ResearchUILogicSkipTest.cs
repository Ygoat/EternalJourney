namespace EternalJourney.ResearchUI.State;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class ResearchUILogicSkipTest : TestClass
{
    public ResearchUILogicSkipTest(Node testScene) : base(testScene) { }

    private static ResearchUILogic Start(BattleRepo repo)
    {
        var logic = new ResearchUILogic();
        logic.Set<IBattleRepo>(repo);
        logic.Set<IAppRepo>(new AppRepo());
        logic.Set(new ResearchUILogic.Settings(5, new ResearchUILogic.Pace(2f, 0.5f), new ResearchUILogic.Pace(2f, 0.5f)));
        logic.Set(new Random(7));
        logic.Set<IGameRepo>(new GameRepo());
        logic.Set<ISaveRepo>(new SaveRepo());
        logic.Start<ResearchUIState.Hidden>();
        repo.AddScrap(BattleRepo.INITIAL_RESEARCH_COST);
        repo.TryStartResearch().ShouldBeTrue();
        return logic;
    }

    [Test]
    public void SkipDuringChargeShowsCardsInstantly()
    {
        using var repo = new BattleRepo();
        var logic = new ResearchUILogic();
        ResearchUILogic.Output.Opened opened = default;
        ResearchUILogic.Output.CardsShown shown = default;
        using var binding = logic.Bind();
        binding
            .OnOutput((in ResearchUILogic.Output.Opened o) => opened = o)
            .OnOutput((in ResearchUILogic.Output.CardsShown o) => shown = o);
        logic.Set<IBattleRepo>(repo);
        logic.Set<IAppRepo>(new AppRepo());
        logic.Set(new ResearchUILogic.Settings(5, new ResearchUILogic.Pace(2f, 0.5f), new ResearchUILogic.Pace(2f, 0.5f)));
        logic.Set(new Random(7));
        logic.Set<IGameRepo>(new GameRepo());
        logic.Set<ISaveRepo>(new SaveRepo());
        logic.Start<ResearchUIState.Hidden>();
        repo.AddScrap(BattleRepo.INITIAL_RESEARCH_COST);
        repo.TryStartResearch();

        logic.Input(new ResearchUILogic.Input.Process(0.1));
        logic.Input(new ResearchUILogic.Input.Skip());

        logic.State.ShouldBeOfType<ResearchUIState.Choosing>();
        shown.Instant.ShouldBeTrue();
        shown.Cards.Count.ShouldBe(5);
        // 溜めでほのめかした色は、実際に出たカードの一番良いレアリティと一致する
        opened.BestRarity.ShouldBe(shown.Cards.Max(c => c.Rarity));
        shown.BestRarity.ShouldBe(opened.BestRarity);
        // 研究中の一時停止はカードを選ぶまで続く
        repo.Paused.Value.ShouldBeTrue();
        logic.Dispose();
    }

    [Test]
    public void SkipDuringRevealDoesNotPickCard()
    {
        using var repo = new BattleRepo();
        var logic = Start(repo);
        int skipped = 0;
        using var binding = logic.Bind();
        binding.OnOutput((in ResearchUILogic.Output.RevealSkipped _) => skipped++);

        logic.Input(new ResearchUILogic.Input.Process(2.5));
        logic.State.ShouldBeOfType<ResearchUIState.Choosing>();
        logic.Input(new ResearchUILogic.Input.Skip());

        skipped.ShouldBe(1);
        logic.State.ShouldBeOfType<ResearchUIState.Choosing>();
        repo.AcquiredCards.Value.Count.ShouldBe(0);

        logic.Input(new ResearchUILogic.Input.CardSelected(0));
        logic.State.ShouldBeOfType<ResearchUIState.Hidden>();
        repo.Paused.Value.ShouldBeFalse();
        logic.Dispose();
    }
}
