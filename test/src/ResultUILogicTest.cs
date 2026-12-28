namespace EternalJourney.ResultUI.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class ResultUILogicTest : TestClass
{
    public ResultUILogicTest(Node testScene) : base(testScene) { }

    private static ResultUILogic Create(GameRepo gameRepo, AppRepo appRepo, bool auto, List<GameEntry> restarts)
    {
        var saveRepo = new SaveRepo();
        saveRepo.SetSettings(saveRepo.Settings with { AutoMode = auto });
        appRepo.GameRestartRequested += restarts.Add;
        var logic = new ResultUILogic();
        logic.Set<IGameRepo>(gameRepo);
        logic.Set<IAppRepo>(appRepo);
        logic.Set<ISaveRepo>(saveRepo);
        logic.Set<IProgressRepo>(new ProgressRepo(saveRepo, appRepo));
        logic.Start<ResultUIState.Waiting>();
        return logic;
    }

    [Test]
    public void AutoRedeploysOnceAfterDelay()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        ResultUILogic logic = Create(gameRepo, appRepo, auto: true, restarts);
        // 結果が出るまでは秒読みしない
        logic.Input(new ResultUILogic.Input.Tick(100f));
        gameRepo.NotifyBattleEnded();

        logic.Input(new ResultUILogic.Input.Tick(ResultUILogic.AUTO_REDEPLOY_DELAY - 0.1f));
        restarts.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.Tick(0.2f));
        logic.Input(new ResultUILogic.Input.Tick(10f));
        logic.Input(new ResultUILogic.Input.RetryPressed());

        restarts.ShouldBe(new[] { GameEntry.LastLoadout });
        logic.Dispose();
    }

    [Test]
    public void ManualModeWaitsForButton()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        ResultUILogic logic = Create(gameRepo, appRepo, auto: false, restarts);
        gameRepo.NotifyBattleEnded();

        logic.Input(new ResultUILogic.Input.Tick(100f));
        restarts.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.LoadoutPressed());

        restarts.ShouldBe(new[] { GameEntry.SelectLoadout });
        logic.Dispose();
    }

    [Test]
    public void TitleStopsCountdown()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        int title = 0;
        appRepo.GoToMenuRequested += () => title++;
        ResultUILogic logic = Create(gameRepo, appRepo, auto: true, restarts);
        gameRepo.NotifyBattleEnded();

        logic.Input(new ResultUILogic.Input.TitlePressed());
        logic.Input(new ResultUILogic.Input.Tick(100f));

        title.ShouldBe(1);
        restarts.ShouldBeEmpty();
        logic.Dispose();
    }

    [Test]
    public void HangarStopsCountdownUntilClosed()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        int opened = 0;
        appRepo.HangarRequested += () => opened++;
        ResultUILogic logic = Create(gameRepo, appRepo, auto: true, restarts);
        gameRepo.NotifyBattleEnded();
        logic.Input(new ResultUILogic.Input.Tick(ResultUILogic.AUTO_REDEPLOY_DELAY - 1f));

        logic.Input(new ResultUILogic.Input.HangarPressed());
        opened.ShouldBe(1);
        logic.Input(new ResultUILogic.Input.Tick(100f));
        restarts.ShouldBeEmpty();

        // 閉じると、秒読みは最初から
        appRepo.NotifyHangarClosed();
        logic.Input(new ResultUILogic.Input.Tick(ResultUILogic.AUTO_REDEPLOY_DELAY - 0.5f));
        restarts.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.Tick(1f));
        restarts.ShouldBe(new[] { GameEntry.LastLoadout });
        logic.Dispose();
    }

    [Test]
    public void CoresAreShownExceptInDebugMode()
    {
        ResultUILogic.ToCores(35, 1250, debug: false).ShouldBe(
            new ResultUILogic.Output.CoresChanged("コア +35（所持 1,250）", true));
        ResultUILogic.ToCores(0, 1250, debug: true).CanOpenHangar.ShouldBeFalse();
    }

    [Test]
    public void NewStageIsAnnounced()
    {
        ResultUILogic.StageOpenedText(null).ShouldBeEmpty();
        ResultUILogic.StageOpenedText(StageCatalog.Get(StageId.Nebula)).ShouldContain("星雲");
    }

    [Test]
    public void DisplayShowsTimeInMinutesAndBest()
    {
        var records = new PlayRecords { BestScore = 900, BestTimeSeconds = 200f };
        ResultUILogic.Output.UpdateDisplay display = ResultUILogic.ToDisplay(
            new BattleResult(500, 125.4f, 30, 1, 4), new RecordOutcome(false, false, records));

        display.Time.ShouldBe("Time: 02:05");
        display.Best.ShouldBe("Best: 900   03:20");
        display.NewRecord.ShouldBeFalse();
    }
}
