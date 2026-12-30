namespace EternalJourney.LaunchMovie.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Launch;
using EternalJourney.App.Domain;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class LaunchMovieLogicTest : TestClass
{
    public LaunchMovieLogicTest(Node testScene) : base(testScene) { }

    [Test]
    public void PlaysThenDissolvesIntoBattleAndCanBeReplayed()
    {
        using var repo = new GameRepo();
        var logic = new LaunchMovieLogic();
        logic.Set<IGameRepo>(repo);
        logic.Set<IProgressRepo>(TestProgress.Fresh());
        int finished = 0;
        int closed = 0;
        LaunchScene? opened = null;
        repo.LaunchFinished += () => finished++;
        using var binding = logic.Bind();
        binding
            .OnOutput((in LaunchMovieLogic.Output.Opened o) => opened = o.Scene)
            .OnOutput((in LaunchMovieLogic.Output.Closed _) => closed++);
        logic.Start<LaunchMovieState.Idle>();

        for (int i = 1; i <= 2; i++)
        {
            logic.Input(new LaunchMovieLogic.Input.Play(LaunchScene.OceanSkim, 2f));
            opened.ShouldBe(LaunchScene.OceanSkim);
            logic.Input(new LaunchMovieLogic.Input.Process(1.9f));
            finished.ShouldBe(i - 1);
            logic.Input(new LaunchMovieLogic.Input.Process(0.2f));
            // 溶けている間にバトルが始まる
            finished.ShouldBe(i);
            closed.ShouldBe(i - 1);
            logic.Input(new LaunchMovieLogic.Input.Process(LaunchMovieLogic.DISSOLVE_DURATION));
            closed.ShouldBe(i);
            logic.State.ShouldBeOfType<LaunchMovieState.Idle>();
        }
        logic.Dispose();
    }

    [Test]
    public void SkipFinishesOnce()
    {
        using var repo = new GameRepo();
        var logic = new LaunchMovieLogic();
        logic.Set<IGameRepo>(repo);
        logic.Set<IProgressRepo>(TestProgress.Fresh());
        int finished = 0;
        repo.LaunchFinished += () => finished++;
        logic.Start<LaunchMovieState.Idle>();

        logic.Input(new LaunchMovieLogic.Input.Skip());
        finished.ShouldBe(0);
        logic.Input(new LaunchMovieLogic.Input.Play(LaunchScene.PlateauNight, 5f));
        logic.Input(new LaunchMovieLogic.Input.Skip());
        logic.Input(new LaunchMovieLogic.Input.Skip());
        finished.ShouldBe(1);
        logic.Dispose();
    }

    [Test]
    public void EverySceneIsPickedAndNeverTwiceInARow()
    {
        var random = new Random(4);
        LaunchScene? previous = null;
        var seen = new HashSet<LaunchScene>();
        for (int i = 0; i < 200; i++)
        {
            LaunchScene next = LaunchScenePicker.Pick(random, previous);
            (next == previous).ShouldBeFalse();
            seen.Add(next);
            previous = next;
        }
        seen.Count.ShouldBe(8);
    }

    [Test]
    public void EveryPlanEndsWithTheSameTopView()
    {
        // 最後はどれもバトルと同じ、真上からの眺めにする
        foreach (LaunchPlan plan in LaunchScenePicker.All.Select(LaunchPlan.Of))
        {
            plan.ShotIndexAt(LaunchPlan.LAUNCH_DURATION).ShouldBe(plan.Shots.Count - 1);
            plan.Shots[^1].Position.At(LaunchPlan.LAUNCH_DURATION).Y.ShouldBe(22.4f, 0.01f);
            plan.Turn.At(LaunchPlan.LAUNCH_DURATION).X.ShouldBe(0f, 0.01f);
            plan.Ship.At(LaunchPlan.LAUNCH_DURATION).Y.ShouldBeGreaterThan(112f);
        }
        // 船は画面の上へ飛び去っている（眺めの半分の高さ 10.4 ＋ 船の半分 3.2 ＋ 噴射）
        LaunchPlan.LeadAt(LaunchPlan.LEAVE_START).ShouldBe(0f);
        LaunchPlan.LeadAt(LaunchPlan.LAUNCH_DURATION).ShouldBeGreaterThan(17f);
    }

    [Test]
    public void EngineRoarsWithThrustAndFadesAsShipLeaves()
    {
        foreach (LaunchPlan plan in LaunchScenePicker.All.Select(LaunchPlan.Of))
        {
            plan.EngineAt(LaunchPlan.LEAVE_START).ShouldBe(1f, 0.01f);
            plan.EngineAt(LaunchPlan.LAUNCH_DURATION).ShouldBe(0.35f, 0.01f);
        }
        LaunchPlan.Of(LaunchScene.PlateauSunset).EngineAt(0f).ShouldBe(0.2f, 0.01f);
    }

    [Test]
    public void TrackDoesNotOvershoot()
    {
        var track = new LaunchTrack((0f, new Vector3(1f, 0f, 0f)), (1f, new Vector3(1f, 0f, 0f)), (2f, new Vector3(5f, 0f, 0f)), (3f, new Vector3(5f, 0f, 0f)));
        for (float t = -0.5f; t < 3.5f; t += 0.05f)
        {
            track.At(t).X.ShouldBeInRange(0.999f, 5.001f);
        }
        track.At(1f).X.ShouldBe(1f, 0.001f);
        track.At(2f).X.ShouldBe(5f, 0.001f);
    }

    [Test]
    public void CrashMovieReportsItsOwnEnd()
    {
        using var repo = new GameRepo();
        var logic = new LaunchMovieLogic();
        logic.Set<IGameRepo>(repo);
        logic.Set<IProgressRepo>(TestProgress.Fresh());
        int launched = 0;
        int crashed = 0;
        repo.LaunchFinished += () => launched++;
        repo.CrashFinished += () => crashed++;
        logic.Start<LaunchMovieState.Idle>();

        logic.Input(new LaunchMovieLogic.Input.Play(LaunchScene.CrashOcean, 5f));
        logic.Input(new LaunchMovieLogic.Input.Skip());
        crashed.ShouldBe(1);
        launched.ShouldBe(0);
        logic.Dispose();
    }
}
