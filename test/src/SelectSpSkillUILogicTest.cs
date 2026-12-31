namespace EternalJourney.SelectUI.State;

using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.App.Domain;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class SelectSpSkillUILogicTest : TestClass
{
    public SelectSpSkillUILogicTest(Node testScene) : base(testScene) { }

    private static (SelectSpSkillUILogic logic, GameRepo repo) Create(out System.Func<SelectSpSkillUILogic.Output.SelectionChanged> last, IProgressRepo? progress = null)
    {
        var repo = new GameRepo();
        var logic = new SelectSpSkillUILogic();
        logic.Set<IGameRepo>(repo);
        logic.Set<IProgressRepo>(progress ?? TestProgress.Everything());
        logic.Set(new System.Random(7));
        SelectSpSkillUILogic.Output.SelectionChanged latest = default;
        var binding = logic.Bind();
        binding.OnOutput((in SelectSpSkillUILogic.Output.SelectionChanged o) => latest = o);
        logic.Start<SelectSpSkillUIState.Idle>();
        last = () => latest;
        return (logic, repo);
    }

    private static int Selected(SelectSpSkillUILogic.Output.SelectionChanged output) => output.Selected.ToList().IndexOf(true);

    private static int Index(SpSkillType type) => SpSkillCatalog.All.ToList().FindIndex(d => d.Type == type);

    [Test]
    public void StartsWithNoSelectionAndCannotConfirm()
    {
        var (logic, repo) = Create(out var last);
        int notified = 0;
        repo.SpSkillSelected += () => notified++;

        Selected(last()).ShouldBe(SelectSpSkillUILogic.NO_SELECTION);
        last().CanConfirm.ShouldBeFalse();
        last().Info.ShouldBe(new[] { SelectSpSkillUILogic.Guide });

        logic.Input(new SelectSpSkillUILogic.Input.ConfirmPressed());
        notified.ShouldBe(0);
        logic.Dispose();
    }

    [Test]
    public void SelectingAnotherReplacesPreviousSelection()
    {
        var (logic, _) = Create(out var last);

        logic.Input(new SelectSpSkillUILogic.Input.SpSkillToggled(0, true));
        logic.Input(new SelectSpSkillUILogic.Input.SpSkillToggled(2, true));

        Selected(last()).ShouldBe(2);
        last().CanConfirm.ShouldBeTrue();
        last().Info.Single().Title.ShouldBe(SpSkillCatalog.All[2].Name);
        last().Info.Single().Body.ShouldBe(SpSkillCatalog.All[2].Description);

        // 選択中のものを押し直すと未選択に戻る
        logic.Input(new SelectSpSkillUILogic.Input.SpSkillToggled(2, false));
        Selected(last()).ShouldBe(SelectSpSkillUILogic.NO_SELECTION);
        logic.Dispose();
    }

    [Test]
    public void RandomSelectsOneAndAllowsConfirm()
    {
        var (logic, _) = Create(out var last);

        logic.Input(new SelectSpSkillUILogic.Input.RandomPressed());

        Selected(last()).ShouldBeInRange(0, SpSkillCatalog.All.Count - 1);
        last().CanConfirm.ShouldBeTrue();
        logic.Dispose();
    }

    [Test]
    public void LockedSpSkillKeepsSelectionAndShowsPrice()
    {
        using ProgressRepo progress = TestProgress.Fresh();
        var (logic, _) = Create(out var last, progress);
        logic.Input(new SelectSpSkillUILogic.Input.SpSkillToggled(Index(SpSkillType.Annihilate), true));

        logic.Input(new SelectSpSkillUILogic.Input.SpSkillToggled(Index(SpSkillType.Dominate), true));
        Selected(last()).ShouldBe(Index(SpSkillType.Annihilate));
        last().Info.Single().Caption.ShouldContain("LOCKED");

        for (int i = 0; i < 20; i++)
        {
            logic.Input(new SelectSpSkillUILogic.Input.RandomPressed());
            new[] { SpSkillType.Annihilate, SpSkillType.Fortress }.ShouldContain(SpSkillCatalog.All[Selected(last())].Type);
        }
        logic.Dispose();
    }

    [Test]
    public void ConfirmSavesSelectedSpSkill()
    {
        var (logic, repo) = Create(out _);
        int notified = 0;
        repo.SpSkillSelected += () => notified++;

        logic.Input(new SelectSpSkillUILogic.Input.SpSkillToggled(1, true));
        logic.Input(new SelectSpSkillUILogic.Input.ConfirmPressed());

        repo.SelectedSpSkill.ShouldBe(SpSkillCatalog.All[1].Type);
        notified.ShouldBe(1);
        logic.Dispose();
    }
}
