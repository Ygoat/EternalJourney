namespace EternalJourney.SelectUI.State;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.App.Domain;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class SelectCrewUILogicTest : TestClass
{
    public SelectCrewUILogicTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 作業クルーの番号（候補は 指揮官 → 作業クルー の順に並ぶ）
    /// </summary>
    private static int Worker(int index) => CrewCatalog.Commanders.Count + index;

    private static int[] Chosen(SelectCrewUILogic.Output.SelectionChanged output, CrewRole role) =>
        Enumerable.Range(0, SelectCrewUILogic.Candidates.Count)
            .Where(i => output.Selected[i] && SelectCrewUILogic.Candidates[i].Role == role).ToArray();

    private static SelectCrewUILogic Create(GameRepo repo, out Func<SelectCrewUILogic.Output.SelectionChanged> last, IProgressRepo? progress = null)
    {
        var logic = new SelectCrewUILogic();
        logic.Set<IGameRepo>(repo);
        logic.Set<IProgressRepo>(progress ?? TestProgress.Everything());
        logic.Set(new Random(3));
        SelectCrewUILogic.Output.SelectionChanged latest = default;
        var binding = logic.Bind();
        binding.OnOutput((in SelectCrewUILogic.Output.SelectionChanged o) => latest = o);
        logic.Start<SelectCrewUIState.Idle>();
        last = () => latest;
        return logic;
    }

    [Test]
    public void OnlyOneCommanderCanBeSelected()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out var last);

        logic.Input(new SelectCrewUILogic.Input.CrewToggled(0, true));
        logic.Input(new SelectCrewUILogic.Input.CrewToggled(2, true));
        Chosen(last(), CrewRole.Commander).Single().ShouldBe(2);
        logic.Dispose();
    }

    [Test]
    public void RandomSelectsCommanderAndFourWorkers()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out var last);

        logic.Input(new SelectCrewUILogic.Input.RandomPressed());

        Chosen(last(), CrewRole.Commander).Length.ShouldBe(1);
        Chosen(last(), CrewRole.Worker).Length.ShouldBe(CrewCatalog.WORKER_COUNT);
        last().CanConfirm.ShouldBeTrue();
        logic.Dispose();
    }

    [Test]
    public void LockedCrewCannotBeSelectedOrRolled()
    {
        using var repo = new GameRepo();
        using ProgressRepo progress = TestProgress.Fresh();
        var logic = Create(repo, out var last, progress);

        logic.Input(new SelectCrewUILogic.Input.CrewToggled(2, true));
        logic.Input(new SelectCrewUILogic.Input.CrewToggled(Worker(2), true));
        last().Selected.ShouldAllBe(selected => !selected);
        last().Info.Single().Caption.ShouldContain("LOCKED");

        for (int i = 0; i < 30; i++)
        {
            logic.Input(new SelectCrewUILogic.Input.RandomPressed());
            last().CanConfirm.ShouldBeTrue();
            Chosen(last(), CrewRole.Commander).Single().ShouldBeInRange(0, 1);
            last().Selected[Worker(2)].ShouldBeFalse();
        }
        logic.Dispose();
    }

    [Test]
    public void FifthWorkerIsRejectedAndConfirmNeedsFour()
    {
        using var repo = new GameRepo();
        int notified = 0;
        repo.CrewSelected += () => notified++;
        var logic = Create(repo, out var last);

        logic.Input(new SelectCrewUILogic.Input.CrewToggled(1, true));
        for (int i = 0; i < 3; i++)
        {
            logic.Input(new SelectCrewUILogic.Input.CrewToggled(Worker(i), true));
        }
        last().CanConfirm.ShouldBeFalse();
        logic.Input(new SelectCrewUILogic.Input.ConfirmPressed());
        notified.ShouldBe(0);

        logic.Input(new SelectCrewUILogic.Input.CrewToggled(Worker(5), true));
        logic.Input(new SelectCrewUILogic.Input.CrewToggled(Worker(6), true));
        last().Selected[Worker(6)].ShouldBeFalse();
        last().CanConfirm.ShouldBeTrue();

        logic.Input(new SelectCrewUILogic.Input.ConfirmPressed());
        notified.ShouldBe(1);
        repo.SelectedCommander.ShouldBe(CrewCatalog.Commanders[1]);
        repo.SelectedWorkers.ShouldBe(new[]
        {
            CrewCatalog.Workers[0], CrewCatalog.Workers[1], CrewCatalog.Workers[2], CrewCatalog.Workers[5],
        });
        logic.Dispose();
    }

    /// <summary>
    /// タブで役割を切り替え、作業クルーは2ページに分けて見せる。タブには乗せた人数を出す
    /// </summary>
    [Test]
    public void TabsAndPagesSplitTheCandidates()
    {
        using var repo = new GameRepo();
        var logic = new SelectCrewUILogic();
        logic.Set<IGameRepo>(repo);
        logic.Set<IProgressRepo>(TestProgress.Everything());
        logic.Set(new Random(3));
        TabView view = default!;
        logic.Bind().OnOutput((in SelectCrewUILogic.Output.TabChanged o) => view = o.View);
        logic.Start<SelectCrewUIState.Idle>();
        view.Visible.Count(visible => visible).ShouldBe(CrewCatalog.Commanders.Count);

        logic.Input(new SelectCrewUILogic.Input.CrewToggled(Worker(0), true));
        logic.Input(new SelectCrewUILogic.Input.TabPressed(1));
        string.Join("/", view.Labels).ShouldBe("指揮官 0/1/作業クルー 1/4");
        view.Pages.ShouldBe(2);
        view.Visible[Worker(0)].ShouldBeTrue();

        logic.Input(new SelectCrewUILogic.Input.PageTurned(1));
        view.Page.ShouldBe(1);
        view.Visible[Worker(0)].ShouldBeFalse();
        view.Visible[Worker(TileSheet.PER_PAGE)].ShouldBeTrue();
        logic.Dispose();
    }
}
