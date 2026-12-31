namespace EternalJourney.BattleMenu.State;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Ui;
using Godot;
using Shouldly;

public class BattleMenuLogicTest : TestClass
{
    public BattleMenuLogicTest(Node testScene) : base(testScene) { }

    private static BattleMenuLogic Create(BattleRepo battleRepo, AppRepo appRepo)
    {
        var logic = new BattleMenuLogic();
        logic.Set<IBattleRepo>(battleRepo);
        logic.Set<IAppRepo>(appRepo);
        logic.Start<BattleMenuState.Waiting>();
        battleRepo.NotifyBattleStarted();
        return logic;
    }

    [Test]
    public void OpeningPausesAndResumingUnpauses()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);
        logic.State.ShouldBeOfType<BattleMenuState.Closed>();

        logic.Input(new BattleMenuLogic.Input.MenuPressed());
        battleRepo.Paused.Value.ShouldBeTrue();

        logic.Input(new BattleMenuLogic.Input.ResumePressed());
        battleRepo.Paused.Value.ShouldBeFalse();
        logic.State.ShouldBeOfType<BattleMenuState.Closed>();
        logic.Dispose();
    }

    [Test]
    public void ResumingKeepsResearchPause()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);

        battleRepo.SetPaused(PauseReason.Research, true);
        logic.Input(new BattleMenuLogic.Input.MenuPressed());
        logic.Input(new BattleMenuLogic.Input.ResumePressed());

        // 研究が終わるまでは止まったまま
        battleRepo.Paused.Value.ShouldBeTrue();
        battleRepo.SetPaused(PauseReason.Research, false);
        battleRepo.Paused.Value.ShouldBeFalse();
        logic.Dispose();
    }

    [Test]
    public void ResultEndsBattleWithGameOver()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);
        int gameOver = 0;
        battleRepo.GameOverOccurred += () => gameOver++;

        logic.Input(new BattleMenuLogic.Input.MenuPressed());
        logic.Input(new BattleMenuLogic.Input.ResultPressed());

        gameOver.ShouldBe(1);
        battleRepo.Paused.Value.ShouldBeFalse();
        logic.State.ShouldBeOfType<BattleMenuState.Unavailable>();
        logic.Dispose();
    }

    [Test]
    public void TitleRequestsMainMenu()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);
        int requested = 0;
        appRepo.GoToMenuRequested += () => requested++;

        logic.Input(new BattleMenuLogic.Input.MenuPressed());
        logic.Input(new BattleMenuLogic.Input.TitlePressed());

        requested.ShouldBe(1);
        // 暗転している間に戦闘が動き出さないよう、止めたままにする
        battleRepo.Paused.Value.ShouldBeTrue();
        logic.Dispose();
    }

    [Test]
    public void GameOverHidesMenu()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);

        battleRepo.NotifyGameOver();

        logic.State.ShouldBeOfType<BattleMenuState.Unavailable>();
        logic.Input(new BattleMenuLogic.Input.MenuPressed());
        battleRepo.Paused.Value.ShouldBeFalse();
        logic.Dispose();
    }

    [Test]
    public void MenuRequestFromBattleUIOpensMenu()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);

        battleRepo.RequestMenu();

        logic.State.ShouldBeOfType<BattleMenuState.Open>();
        battleRepo.Paused.Value.ShouldBeTrue();
        logic.Dispose();
    }

    [Test]
    public void MenuCannotBeOpenedWhileSinking()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);

        battleRepo.SinkShip();
        logic.State.ShouldBeOfType<BattleMenuState.Unavailable>();
        battleRepo.RequestMenu();
        battleRepo.Paused.Value.ShouldBeFalse();
        logic.Dispose();
    }

    /// <summary>
    /// 開くと「システム」から始まり、「バトル」に切り替えると研究の効果が並ぶ
    /// </summary>
    [Test]
    public void BattleTabListsAcquiredResearch()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);
        var tabs = new List<BattleMenuTab>();
        IReadOnlyList<InfoEntry> entries = System.Array.Empty<InfoEntry>();
        logic.Bind()
            .OnOutput((in BattleMenuLogic.Output.TabChanged o) => tabs.Add(o.Tab))
            .OnOutput((in BattleMenuLogic.Output.ResearchShown o) => entries = o.Entries);

        logic.Input(new BattleMenuLogic.Input.MenuPressed());
        logic.Input(new BattleMenuLogic.Input.TabPressed(BattleMenuTab.Battle));
        tabs.ShouldBe(new[] { BattleMenuTab.System, BattleMenuTab.Battle });
        entries.ShouldBe(new[] { AcquiredResearch.Guide });

        logic.Input(new BattleMenuLogic.Input.ResumePressed());
        battleRepo.ApplyResearchCard(new ResearchCard(ResearchCardType.AtkUp, ResearchRarity.Rare));
        logic.Input(new BattleMenuLogic.Input.MenuPressed());
        tabs[^1].ShouldBe(BattleMenuTab.System);
        logic.Input(new BattleMenuLogic.Input.TabPressed(BattleMenuTab.Battle));
        entries.Single().Title.ShouldBe("攻撃力増強");
        logic.Dispose();
    }
}
