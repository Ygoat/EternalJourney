namespace EternalJourney.BattleMenu.State;

using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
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
        logic.Set<ISaveRepo>(new SaveRepo());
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
        battleRepo.Paused.Value.ShouldBeFalse();
        logic.Dispose();
    }

    [Test]
    public void VolumeIsClampedAndShownAsPercent()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);
        BattleMenuLogic.Output.VolumeChanged last = default;
        using var binding = logic.Bind();
        binding.OnOutput((in BattleMenuLogic.Output.VolumeChanged o) => last = o);

        logic.Input(new BattleMenuLogic.Input.MenuPressed());
        logic.Input(new BattleMenuLogic.Input.VolumeChanged(0.35f));
        appRepo.MasterVolume.Value.ShouldBe(0.35f, 0.0001f);
        last.VolumeText.ShouldBe("35%");

        logic.Input(new BattleMenuLogic.Input.VolumeChanged(1.7f));
        appRepo.MasterVolume.Value.ShouldBe(1f);
        last.VolumeText.ShouldBe("100%");
        logic.Dispose();
    }

    [Test]
    public void BgmVolumeIsSeparateFromMaster()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);
        float master = appRepo.MasterVolume.Value;

        logic.Input(new BattleMenuLogic.Input.MenuPressed());
        logic.Input(new BattleMenuLogic.Input.BgmVolumeChanged(0f));

        appRepo.BgmVolume.Value.ShouldBe(0f);
        appRepo.MasterVolume.Value.ShouldBe(master);
        logic.Dispose();
    }

    [Test]
    public void PolicyIsSavedAndShown()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = Create(battleRepo, appRepo);
        ResearchPolicy? shown = null;
        using var binding = logic.Bind();
        binding.OnOutput((in BattleMenuLogic.Output.PolicyChanged o) => shown = o.Policy);

        logic.Input(new BattleMenuLogic.Input.MenuPressed());
        shown.ShouldBe(ResearchPolicy.Balanced);
        logic.Input(new BattleMenuLogic.Input.PolicySelected(ResearchPolicy.Defense));
        shown.ShouldBe(ResearchPolicy.Defense);
        logic.Get<ISaveRepo>().Settings.ResearchPolicy.ShouldBe(ResearchPolicy.Defense);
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
}
