namespace EternalJourney.Menu.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using Godot;
using Shouldly;

public class MenuLogicTest : TestClass
{
    public MenuLogicTest(Node testScene) : base(testScene) { }

    private static readonly string[] FullIntro = { "Reset", "Logo", "Buttons", "Demo" };

    private static readonly string[] SkippedIntro = { "Reset", "Logo", "All", "Demo" };

    private static readonly string[] Destinations = { "Quick", nameof(GameEntry.SelectLoadout), "Quit" };

    private static readonly string[] DepartedEarly = { "Reset", "Logo", "Buttons", "Depart" };

    private static readonly string[] Replayed = { "Logo" };

    private static MenuLogic Create(List<string> outputs, IAppRepo? appRepo = null, IProgressRepo? progress = null, ISaveRepo? saveRepo = null)
    {
        var logic = new MenuLogic();
        logic.Set(saveRepo ?? new SaveRepo());
        logic.Set<IAppRepo>(appRepo ?? new AppRepo());
        logic.Set<IProgressRepo>(progress ?? TestProgress.Fresh());
        var binding = logic.Bind();
        binding
            .OnOutput((in MenuLogic.Output.Reset _) => outputs.Add("Reset"))
            .OnOutput((in MenuLogic.Output.FadeInLogo _) => outputs.Add("Logo"))
            .OnOutput((in MenuLogic.Output.FadeInButtons _) => outputs.Add("Buttons"))
            .OnOutput((in MenuLogic.Output.ShowAllNow _) => outputs.Add("All"))
            .OnOutput((in MenuLogic.Output.StartDemo _) => outputs.Add("Demo"))
            .OnOutput((in MenuLogic.Output.Depart _) => outputs.Add("Depart"));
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
        first.RecordText.ShouldBe("");

        saveRepo.SetLoadout(new EternalJourney.Game.Domain.GameRepo().ToLoadout());
        saveRepo.RecordBattle(new BattleResult(700, 65f, 1, 0, 2));
        MenuLogic.Output.ShowLastPlay second = MenuLogic.ToLastPlay(saveRepo);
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
    public void HangarOpensOverTitleAndCoresStayCurrent()
    {
        using var appRepo = new AppRepo();
        using ProgressRepo progress = TestProgress.Fresh(new ProgressData { Cores = 1234 });
        int requested = 0;
        appRepo.HangarRequested += () => requested++;
        var logic = Create(new List<string>(), appRepo, progress);
        string cores = "";
        logic.Bind().OnOutput((in MenuLogic.Output.CoresChanged o) => cores = o.Text);

        logic.Input(new MenuLogic.Input.Shown());
        cores.ShouldBe("1,234");
        // ロゴが出ている間はボタンがまだない
        logic.Input(new MenuLogic.Input.ButtonPressed(MenuChoice.Hangar));
        requested.ShouldBe(0);
        logic.Input(new MenuLogic.Input.LogoShown());
        logic.Input(new MenuLogic.Input.ButtonPressed(MenuChoice.Hangar));
        requested.ShouldBe(1);
        logic.State.ShouldBeOfType<MenuState.Ready>();

        progress.TryBuy("Weapon.Scatter").ShouldBeTrue();
        cores.ShouldBe("1,174");
        logic.Dispose();
    }

    [Test]
    public void OptionsOpensFromTitle()
    {
        using var appRepo = new AppRepo();
        int requested = 0;
        appRepo.OptionsRequested += () => requested++;
        var logic = Create(new List<string>(), appRepo);

        logic.Input(new MenuLogic.Input.Shown());
        logic.Input(new MenuLogic.Input.LogoShown());
        logic.Input(new MenuLogic.Input.ButtonPressed(MenuChoice.Options));
        requested.ShouldBe(1);
        logic.State.ShouldBeOfType<MenuState.Ready>();
        logic.Input(new MenuLogic.Input.ButtonPressed(MenuChoice.Options));
        requested.ShouldBe(2);
        logic.Dispose();
    }

    /// <summary>
    /// クイックスタートはビルド選びから、デバッグは選択画面から始める。終了はそのまま閉じる
    /// </summary>
    [Test]
    public void EachStartHasItsOwnDestinationAndQuitCloses()
    {
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        saveRepo.SetLoadout(new EternalJourney.Game.Domain.GameRepo().ToLoadout());
        var opened = new List<string>();
        appRepo.BriefingRequested += () => opened.Add("Quick");
        appRepo.LaunchRequested += entry => opened.Add($"{entry}");
        appRepo.QuitRequested += () => opened.Add("Quit");
        MenuLogic logic = Create(new List<string>(), appRepo, saveRepo: saveRepo);
        logic.Input(new MenuLogic.Input.Shown());
        logic.Input(new MenuLogic.Input.LogoShown());

        logic.Input(new MenuLogic.Input.ButtonPressed(MenuChoice.QuickStart));
        logic.Input(new MenuLogic.Input.ButtonPressed(MenuChoice.Debug));
        appRepo.IsDebugMode.ShouldBeTrue();
        logic.Input(new MenuLogic.Input.ButtonPressed(MenuChoice.Quit));
        opened.ShouldBe(Destinations);
        logic.Dispose();
    }

    /// <summary>
    /// スタートを押したら、自機が飛び去るのを待ってから選択画面へ移る。その間はほかのボタンを受け付けない
    /// </summary>
    [Test]
    public void StartWaitsForTheShipToDepart()
    {
        using var appRepo = new AppRepo();
        var launched = new List<GameEntry>();
        int options = 0;
        appRepo.LaunchRequested += launched.Add;
        appRepo.OptionsRequested += () => options++;
        var outputs = new List<string>();
        MenuLogic logic = Create(outputs, appRepo);
        logic.Input(new MenuLogic.Input.Shown());
        logic.Input(new MenuLogic.Input.LogoShown());

        logic.Input(new MenuLogic.Input.ButtonPressed(MenuChoice.Start));
        logic.Input(new MenuLogic.Input.ButtonPressed(MenuChoice.Start));
        logic.Input(new MenuLogic.Input.ButtonPressed(MenuChoice.Options));
        outputs.ShouldBe(DepartedEarly);
        options.ShouldBe(0);
        launched.ShouldBeEmpty();

        logic.Input(new MenuLogic.Input.ShipDeparted());
        launched.ShouldBe(new[] { GameEntry.SelectLoadout });
        logic.Input(new MenuLogic.Input.Hidden());
        logic.State.ShouldBeOfType<MenuState.Inactive>();
        logic.Dispose();
    }

    /// <summary>
    /// オプションでデータを消したら、タイトルの記録もその場で消える
    /// </summary>
    [Test]
    public void ErasingClearsTheRecordOnTheTitle()
    {
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        saveRepo.RecordBattle(new BattleResult(700, 65f, 1, 0, 2));
        using var progress = new ProgressRepo(saveRepo, appRepo);
        progress.AddBattle(new BattleResult(700, 65f, 1, 0, 2));
        var logic = Create(new List<string>(), appRepo, progress, saveRepo);
        string record = "";
        logic.Bind().OnOutput((in MenuLogic.Output.ShowLastPlay o) => record = o.RecordText);
        logic.Input(new MenuLogic.Input.Shown());
        logic.Input(new MenuLogic.Input.Skip());
        record.ShouldNotBeEmpty();

        progress.EraseAll();
        record.ShouldBeEmpty();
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
