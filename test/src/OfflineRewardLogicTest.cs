namespace EternalJourney.OfflineReward.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;
using Godot;
using Shouldly;

public class OfflineRewardLogicTest : TestClass
{
    public OfflineRewardLogicTest(Node testScene) : base(testScene) { }

    [Test]
    public void OffersOnceWhenReturningToTheTitle()
    {
        var clock = new TestProgress.Clock();
        var data = new ProgressData { EarnRate = 40f, LastSeen = clock.Now };
        clock.Now = clock.Now.AddMinutes(200);
        using ProgressRepo progress = TestProgress.Fresh(data, clock);
        using var appRepo = new AppRepo();
        var offers = new List<OfflineRewardLogic.Output.Offered>();
        var logic = new OfflineRewardLogic();
        logic.Set<IAppRepo>(appRepo);
        logic.Set<IProgressRepo>(progress);
        logic.Bind().OnOutput((in OfflineRewardLogic.Output.Offered o) => offers.Add(o));
        logic.Start<OfflineRewardState.Hidden>();
        offers.ShouldBeEmpty();

        appRepo.OnMainMenuEntered();
        offers.Count.ShouldBe(1);
        offers[0].AwayText.ShouldContain("3時間20分");
        offers[0].CoresText.ShouldBe("+2,000");

        logic.Input(new OfflineRewardLogic.Input.ClaimPressed());
        progress.Progress.Value.Cores.ShouldBe(2000);
        logic.State.ShouldBeOfType<OfflineRewardState.Hidden>();
        appRepo.OnMainMenuEntered();
        offers.Count.ShouldBe(1);
        logic.Dispose();
    }
}
