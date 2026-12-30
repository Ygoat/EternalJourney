namespace EternalJourney.ResearchLab.State;

using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using Godot;
using Shouldly;

public class ResearchLabLogicTest : TestClass
{
    public ResearchLabLogicTest(Node testScene) : base(testScene) { }

    [Test]
    public void BecomesAvailableWhenGaugeIsFull()
    {
        using var repo = new BattleRepo();
        var logic = new ResearchLabLogic();
        logic.Set<IBattleRepo>(repo);
        ResearchLabLogic.Output.AvailabilityChanged last = default;
        using var binding = logic.Bind();
        binding.OnOutput((in ResearchLabLogic.Output.AvailabilityChanged o) => last = o);

        logic.Start<ResearchLabState.Watching>();

        last.CanResearch.ShouldBeFalse();

        repo.AddScrap(BattleRepo.INITIAL_RESEARCH_COST - 1);
        last.CanResearch.ShouldBeFalse();
        last.Charge.ShouldBeLessThan(1f);

        repo.AddScrap(1);
        last.CanResearch.ShouldBeTrue();
        last.Charge.ShouldBe(1f);

        // 研究を始めるとゲージは減り、また溜め直す
        repo.TryStartResearch();
        last.CanResearch.ShouldBeFalse();
        last.Charge.ShouldBe(0f);
        logic.Dispose();
    }

    [Test]
    public void ChargeGrowsWithScrapAndFiresOnceWhenFull()
    {
        using var repo = new BattleRepo();
        var logic = new ResearchLabLogic();
        logic.Set<IBattleRepo>(repo);
        float charge = -1f;
        int charged = 0;
        using var binding = logic.Bind();
        binding
            .OnOutput((in ResearchLabLogic.Output.AvailabilityChanged o) => charge = o.Charge)
            .OnOutput((in ResearchLabLogic.Output.Charged _) => charged++);
        logic.Start<ResearchLabState.Watching>();
        charge.ShouldBe(0f);

        repo.AddScrap(3);
        charge.ShouldBe(3f / BattleRepo.INITIAL_RESEARCH_COST, 0.001f);
        charged.ShouldBe(0);

        // 溜まった後に増えても、知らせは1回だけ
        repo.AddScrap(BattleRepo.INITIAL_RESEARCH_COST);
        repo.AddScrap(3);
        charge.ShouldBe(1f);
        charged.ShouldBe(1);
        logic.Dispose();
    }

    [Test]
    public void AutoModeStartsResearchOnceUntilFinished()
    {
        using var repo = new BattleRepo();
        int started = 0;
        repo.ResearchStarted += () => started++;
        var logic = new ResearchLabLogic();
        logic.Set<IBattleRepo>(repo);
        logic.Start<ResearchLabState.Watching>();

        repo.SetAutoMode(true);
        // コストの4倍あっても、研究中は次の研究を始めない
        repo.AddScrap(BattleRepo.INITIAL_RESEARCH_COST * 4);
        started.ShouldBe(1);
        repo.Scrap.Value.ShouldBe(BattleRepo.INITIAL_RESEARCH_COST * 3);

        // カードを選んで研究 UI が閉じたら、次の研究が自動で始まる
        repo.ApplyResearchCard(new EternalJourney.Cores.Models.Research.ResearchCard(
            EternalJourney.Cores.Models.Research.ResearchCardType.AtkUp,
            EternalJourney.Cores.Models.Research.ResearchRarity.Common));
        repo.NotifyResearchFinished();
        started.ShouldBe(2);
        logic.Dispose();
    }
}
