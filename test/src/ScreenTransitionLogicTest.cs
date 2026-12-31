namespace EternalJourney.ScreenTransition.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.App.State;
using EternalJourney.Cores.Models.Display;
using EternalJourney.Game.Domain;
using EternalJourney.Game.State;
using Godot;
using Shouldly;

public class ScreenTransitionLogicTest : TestClass
{
    public ScreenTransitionLogicTest(Node testScene) : base(testScene) { }

    private const float FRAME = 1f / 60f;

    private static ScreenTransitionLogic Create(IAppRepo appRepo)
    {
        var logic = new ScreenTransitionLogic();
        logic.Set(appRepo);
        logic.Start<ScreenTransitionState.Open>();
        return logic;
    }

    /// <summary>
    /// 決まった状態になるまで進め、かかった時間（秒）を返す
    /// </summary>
    private static float RunUntil<TState>(ScreenTransitionLogic logic) where TState : ScreenTransitionState
    {
        int frames = 0;
        while (logic.State is not TState && frames < 600)
        {
            logic.Input(new ScreenTransitionLogic.Input.Tick(FRAME));
            frames++;
        }
        logic.State.ShouldBeOfType<TState>();
        return frames * FRAME;
    }

    [Test]
    public void ChangesOnlyWhileFullyCovered()
    {
        using var appRepo = new AppRepo();
        ScreenTransitionLogic logic = Create(appRepo);
        var amounts = new List<float>();
        var shields = new List<bool>();
        logic.Bind()
            .OnOutput((in ScreenTransitionLogic.Output.CoverChanged o) => amounts.Add(o.Amount))
            .OnOutput((in ScreenTransitionLogic.Output.ShieldChanged o) => shields.Add(o.Enabled));
        float? coveredAt = null;

        appRepo.PlayTransition(ScreenCover.Door, () => coveredAt = amounts[^1]);
        RunUntil<ScreenTransitionState.Shut>(logic);
        // 隠れきった絵が出るまでは、まだ入れ替えない
        coveredAt.ShouldBeNull();
        RunUntil<ScreenTransitionState.Holding>(logic);
        coveredAt.ShouldBe(1f);
        shields.ShouldBe(new[] { true });
        RunUntil<ScreenTransitionState.Opening>(logic);
        shields.ShouldBe(new[] { true, false });
        RunUntil<ScreenTransitionState.Open>(logic);
        amounts[^1].ShouldBe(0f);
        logic.Dispose();
    }

    [Test]
    public void RepeatedRequestsAreDroppedUntilItOpens()
    {
        using var appRepo = new AppRepo();
        ScreenTransitionLogic logic = Create(appRepo);
        var changed = new List<int>();

        appRepo.PlayTransition(ScreenCover.Door, () => changed.Add(1));
        appRepo.PlayTransition(ScreenCover.Door, () => changed.Add(2));
        RunUntil<ScreenTransitionState.Holding>(logic);
        appRepo.PlayTransition(ScreenCover.Door, () => changed.Add(3));
        RunUntil<ScreenTransitionState.Opening>(logic);
        // 開き始めたら次を受け付ける
        appRepo.PlayTransition(ScreenCover.Black, () => changed.Add(4));
        RunUntil<ScreenTransitionState.Holding>(logic);

        changed.ShouldBe(new[] { 1, 4 });
        logic.Dispose();
    }

    /// <summary>
    /// 中身の入れ替えで1フレームが長くなっても、開く動きは飛ばさない
    /// </summary>
    [Test]
    public void LongFrameDoesNotSkipTheOpening()
    {
        using var appRepo = new AppRepo();
        ScreenTransitionLogic logic = Create(appRepo);
        appRepo.PlayTransition(ScreenCover.Black, () => { });
        RunUntil<ScreenTransitionState.Opening>(logic);

        logic.Input(new ScreenTransitionLogic.Input.Tick(2f));

        logic.State.ShouldBeOfType<ScreenTransitionState.Opening>();
        RunUntil<ScreenTransitionState.Open>(logic).ShouldBeGreaterThan(0.2f);
        logic.Dispose();
    }

    [Test]
    public void SelectScreensChangeBehindTheDoor()
    {
        using var appRepo = new AppRepo();
        using var gameRepo = new GameRepo();
        ScreenTransitionLogic transition = Create(appRepo);
        var covers = new List<ScreenCover>();
        appRepo.TransitionRequested += (cover, _) => covers.Add(cover);
        var game = new GameLogic();
        game.Set<IGameRepo>(gameRepo);
        game.Set<IAppRepo>(appRepo);
        game.Set<ISaveRepo>(new SaveRepo());
        game.Start<GameState.SelectStagePhase>();

        gameRepo.NotifyStageSelected();
        // 決定を連打しても1つしか進まない
        gameRepo.NotifyStageSelected();
        game.State.ShouldBeOfType<GameState.SelectStagePhase>();
        RunUntil<ScreenTransitionState.Open>(transition);
        game.State.ShouldBeOfType<GameState.SelectWeaponPhase>();

        gameRepo.RequestBack();
        game.State.ShouldBeOfType<GameState.SelectWeaponPhase>();
        RunUntil<ScreenTransitionState.Open>(transition);
        game.State.ShouldBeOfType<GameState.SelectStagePhase>();
        covers.ShouldAllBe(cover => cover == ScreenCover.Door);
        game.Dispose();
        transition.Dispose();
    }

    /// <summary>
    /// タイトルとの行き来は暗転、選択画面からのやり直しは扉。すぐ出撃するときは何も挟まない
    /// </summary>
    [Test]
    public void AppPicksTheCoverForEachMove()
    {
        using var appRepo = new AppRepo();
        var covers = new List<ScreenCover>();
        appRepo.TransitionRequested += (cover, covered) =>
        {
            covers.Add(cover);
            covered();
        };
        var saveRepo = new SaveRepo();
        using var progress = new ProgressRepo(saveRepo, appRepo);
        var app = new AppLogic();
        app.Set<IAppRepo>(appRepo);
        app.Set<ISaveRepo>(saveRepo);
        app.Set<IProgressRepo>(progress);
        app.Start<AppState.MainMenu>();

        appRepo.RequestLaunch(GameEntry.SelectLoadout);
        app.State.ShouldBeOfType<AppState.InGame>();
        covers.ShouldBe(new[] { ScreenCover.Black });
        appRepo.RequestRestartGame(GameEntry.SelectLoadout);
        covers[^1].ShouldBe(ScreenCover.Door);
        appRepo.RequestGoToMenu();
        app.State.ShouldBeOfType<AppState.MainMenu>();
        covers.Count.ShouldBe(3);
        covers[^1].ShouldBe(ScreenCover.Black);

        appRepo.RequestLaunch(GameEntry.LastLoadout);
        appRepo.RequestRestartGame(GameEntry.LastLoadout);
        app.State.ShouldBeOfType<AppState.InGame>();
        covers.Count.ShouldBe(3);
        app.Dispose();
    }
}
