namespace EternalJourney.Cores.Models.Launch;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.LaunchMovie;
using Godot;
using Shouldly;

public class CrashCatalogTest : TestClass
{
    public CrashCatalogTest(Node testScene) : base(testScene) { }

    [Test]
    public void EverySiteHasItsOwnPairOfMovies()
    {
        CrashSite[] sites = Enum.GetValues<CrashSite>();
        var scenes = new HashSet<LaunchScene>(LaunchScenePicker.All);
        foreach (CrashSite site in sites)
        {
            LaunchScene crash = CrashCatalog.CrashSceneOf(site);
            LaunchScene relaunch = CrashCatalog.RelaunchSceneOf(site);
            scenes.Add(crash).ShouldBeTrue();
            scenes.Add(relaunch).ShouldBeTrue();
            CrashCatalog.SiteOf(crash).ShouldBe(site);
            CrashCatalog.SiteOf(relaunch).ShouldBe(site);
            CrashCatalog.IsCrash(crash).ShouldBeTrue();
            CrashCatalog.IsRelaunch(relaunch).ShouldBeTrue();
            CrashCatalog.IsCrash(relaunch).ShouldBeFalse();
        }
        scenes.Count.ShouldBe(Enum.GetValues<LaunchScene>().Length);
        LaunchScenePicker.All.All(scene => CrashCatalog.SiteOf(scene) is null).ShouldBeTrue();
    }

    [Test]
    public void PicksPlanetsNearTheStageAndNeverTheSameTwice()
    {
        var random = new Random(3);
        foreach (StageId stage in Enum.GetValues<StageId>())
        {
            CrashSite? previous = null;
            for (int i = 0; i < 40; i++)
            {
                CrashSite next = CrashCatalog.Pick(random, stage, previous);
                next.ShouldNotBe(previous ?? (CrashSite)(-1));
                CrashCatalog.SitesNear(stage).ShouldContain(next);
                previous = next;
            }
        }
    }

    [Test]
    public void ShipRestsWhereItCrashedAndLeavesFromThere()
    {
        foreach (CrashSite site in Enum.GetValues<CrashSite>())
        {
            LaunchPlan crash = LaunchPlan.Of(CrashCatalog.CrashSceneOf(site));
            LaunchPlan relaunch = LaunchPlan.Of(CrashCatalog.RelaunchSceneOf(site));
            crash.IsCrash.ShouldBeTrue();
            crash.Duration.ShouldBe(LaunchPlan.CRASH_DURATION);
            // 止まった場所と、次に飛び立つ場所が同じ。修理が済んでいるので、船は傾いていない
            crash.Ship.At(crash.Duration).DistanceTo(relaunch.Ship.At(0f)).ShouldBeLessThan(0.7f);
            relaunch.Turn.At(0f).X.ShouldBe(0f);
            relaunch.Turn.At(0f).Z.ShouldBe(0f);
            crash.EngineAt(crash.Duration).ShouldBe(0f, 0.01f);
            // 飛び立った後は、ふだんの出撃と同じ眺めで終わる
            relaunch.Shots[^1].Position.At(LaunchPlan.LAUNCH_DURATION).Y.ShouldBe(22.4f, 0.01f);
            relaunch.Ship.At(LaunchPlan.LAUNCH_DURATION).Y.ShouldBeGreaterThan(112f);
        }
    }
}
