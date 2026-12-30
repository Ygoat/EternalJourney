namespace EternalJourney.SelectUI.State;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Game.Domain;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Ui;
using Godot;
using Shouldly;

public class SelectSkillUILogicTest : TestClass
{
    public SelectSkillUILogicTest(Node testScene) : base(testScene) { }

    private static SelectSkillUILogic Create(GameRepo repo, out Func<SelectSkillUILogic.Output.SelectionChanged> last)
    {
        var logic = new SelectSkillUILogic();
        logic.Set<IGameRepo>(repo);
        logic.Set(new Random(9));
        SelectSkillUILogic.Output.SelectionChanged latest = default;
        var binding = logic.Bind();
        binding.OnOutput((in SelectSkillUILogic.Output.SelectionChanged o) => latest = o);
        logic.Start<SelectSkillUIState.Idle>();
        last = () => latest;
        return logic;
    }

    [Test]
    public void FifthSkillIsRejected()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out var last);

        for (int i = 0; i < 5; i++)
        {
            logic.Input(new SelectSkillUILogic.Input.SkillToggled(i, true));
        }

        last().Selected.Count(s => s).ShouldBe(SelectSkillUILogic.MAX_SKILLS);
        last().Selected[4].ShouldBeFalse();

        logic.Input(new SelectSkillUILogic.Input.SelectButtonPressed());
        repo.SelectedSkills.ShouldBe(SkillCatalog.All.Take(4).Select(s => s.Type).ToList());
        logic.Dispose();
    }

    [Test]
    public void TabsSplitSkillsAndCountTheSelection()
    {
        using var repo = new GameRepo();
        var logic = new SelectSkillUILogic();
        logic.Set<IGameRepo>(repo);
        logic.Set(new Random(9));
        TabView view = default!;
        var binding = logic.Bind();
        binding.OnOutput((in SelectSkillUILogic.Output.TabChanged o) => view = o.View);
        logic.Start<SelectSkillUIState.Idle>();

        view.Active.ShouldBe(0);
        view.Visible.Count(v => v).ShouldBe(10);
        logic.Input(new SelectSkillUILogic.Input.SkillToggled(0, true));
        logic.Input(new SelectSkillUILogic.Input.SkillToggled(3, true));
        logic.Input(new SelectSkillUILogic.Input.TabPressed(2));
        string.Join("/", view.Labels).ShouldBe("攻撃 2/武器/守り・支援");
        view.Visible.Select((v, i) => v ? i : -1).Where(i => i >= 0).ShouldAllBe(i => SkillCatalog.All[i].Group == SkillGroup.Support);
        logic.Dispose();
    }

    [Test]
    public void RandomSelectsExactlyFour()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out var last);

        logic.Input(new SelectSkillUILogic.Input.RandomPressed());

        last().Selected.Count(s => s).ShouldBe(SelectSkillUILogic.MAX_SKILLS);
        logic.Dispose();
    }

    [Test]
    public void CanConfirmOnlyWhileAnySkillIsSelected()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out var last);
        int confirmed = 0;
        repo.SkillSelected += () => confirmed++;

        last().CanConfirm.ShouldBeFalse();
        logic.Input(new SelectSkillUILogic.Input.SelectButtonPressed());
        confirmed.ShouldBe(0);

        logic.Input(new SelectSkillUILogic.Input.SkillToggled(2, true));
        last().CanConfirm.ShouldBeTrue();
        logic.Input(new SelectSkillUILogic.Input.SkillToggled(2, false));
        last().CanConfirm.ShouldBeFalse();

        logic.Input(new SelectSkillUILogic.Input.SkillToggled(2, true));
        logic.Input(new SelectSkillUILogic.Input.SelectButtonPressed());
        confirmed.ShouldBe(1);
        logic.Dispose();
    }
}
