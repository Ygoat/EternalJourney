namespace EternalJourney.BattleOpening.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using Godot;
using Shouldly;

public class BattleOpeningLogicTest : TestClass
{
    public BattleOpeningLogicTest(Node testScene) : base(testScene) { }

    [Test]
    public void ShowsTitleOnArrivalThenEngagesAfterLull()
    {
        using var repo = new BattleRepo();
        var logic = new BattleOpeningLogic();
        logic.Set<IBattleRepo>(repo);
        var titles = new List<BattleOpeningLogic.Output.TitleShown>();
        using var binding = logic.Bind();
        binding.OnOutput((in BattleOpeningLogic.Output.TitleShown o) => titles.Add(o));
        logic.Start<BattleOpeningState.WaitingShip>();

        // 船が着くまでは、どれだけ待っても何も起きない
        logic.Input(new BattleOpeningLogic.Input.Process(10f));
        titles.ShouldBeEmpty();

        repo.NotifyShipArrived(Vector2.Zero);
        titles.Count.ShouldBe(1);
        titles[0].Text.ShouldBe("Start A Journey");
        titles[0].Duration.ShouldBe(1.5f);

        logic.Input(new BattleOpeningLogic.Input.Process(1.4f));
        logic.State.ShouldBeOfType<BattleOpeningState.ShowingTitle>();
        logic.Input(new BattleOpeningLogic.Input.Process(0.1f));
        logic.State.ShouldBeOfType<BattleOpeningState.Lull>();

        logic.Input(new BattleOpeningLogic.Input.Process(2.9f));
        repo.Engaged.Value.ShouldBeFalse();
        logic.Input(new BattleOpeningLogic.Input.Process(0.11f));
        repo.Engaged.Value.ShouldBeTrue();
        titles.Count.ShouldBe(1);
        logic.Dispose();
    }
}
