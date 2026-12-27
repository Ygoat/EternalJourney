namespace EternalJourney.Menu.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Save;
using Godot;
using Shouldly;

public class MenuLogicTest : TestClass
{
    public MenuLogicTest(Node testScene) : base(testScene) { }

    private static readonly string[] FullIntro = { "Reset", "Logo", "Buttons", "Demo" };

    private static readonly string[] SkippedIntro = { "Reset", "Logo", "All", "Demo" };

    private static readonly string[] Replayed = { "Logo" };

    private static MenuLogic Create(List<string> outputs)
    {
        var logic = new MenuLogic();
        logic.Set<ISaveRepo>(new SaveRepo());
        var binding = logic.Bind();
        binding
            .OnOutput((in MenuLogic.Output.Reset _) => outputs.Add("Reset"))
            .OnOutput((in MenuLogic.Output.FadeInLogo _) => outputs.Add("Logo"))
            .OnOutput((in MenuLogic.Output.FadeInButtons _) => outputs.Add("Buttons"))
            .OnOutput((in MenuLogic.Output.ShowAllNow _) => outputs.Add("All"))
            .OnOutput((in MenuLogic.Output.StartDemo _) => outputs.Add("Demo"));
        logic.Start<MenuState.Inactive>();
        return logic;
    }

    [Test]
    public void IntroRunsLogoThenButtonsThenDemo()
    {
        var outputs = new List<string>();
        var logic = Create(outputs);

        logic.Input(new MenuLogic.Input.Shown());
        logic.Input(new MenuLogic.Input.LogoShown());
        logic.Input(new MenuLogic.Input.ButtonsShown());

        outputs.ShouldBe(FullIntro);
        logic.Dispose();
    }

    [Test]
    public void LastPlayIsShownOnlyAfterFirstBattle()
    {
        var saveRepo = new SaveRepo();
        MenuLogic.Output.ShowLastPlay first = MenuLogic.ToLastPlay(saveRepo);
        first.CanQuickStart.ShouldBeFalse();
        first.RecordText.ShouldBe("");

        saveRepo.SetLoadout(new EternalJourney.Game.Domain.GameRepo().ToLoadout());
        saveRepo.RecordBattle(new BattleResult(700, 65f, 1, 0, 2));
        MenuLogic.Output.ShowLastPlay second = MenuLogic.ToLastPlay(saveRepo);
        second.CanQuickStart.ShouldBeTrue();
        second.RecordText.ShouldBe("Best: 700   01:05   Battles: 1");
    }

    [Test]
    public void SkipShowsEverythingAndStartsDemo()
    {
        var outputs = new List<string>();
        var logic = Create(outputs);

        logic.Input(new MenuLogic.Input.Shown());
        logic.Input(new MenuLogic.Input.Skip());
        // 演出が終わった後のタップは何もしない
        logic.Input(new MenuLogic.Input.Skip());

        outputs.ShouldBe(SkippedIntro);
        logic.State.ShouldBeOfType<MenuState.Ready>();
        logic.Dispose();
    }

    [Test]
    public void HidingResetsSoIntroReplaysNextTime()
    {
        var outputs = new List<string>();
        var logic = Create(outputs);

        logic.Input(new MenuLogic.Input.Shown());
        logic.Input(new MenuLogic.Input.Skip());
        logic.Input(new MenuLogic.Input.Hidden());
        outputs.Clear();
        logic.Input(new MenuLogic.Input.Shown());

        outputs.ShouldBe(Replayed);
        logic.Dispose();
    }
}
