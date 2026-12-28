namespace EternalJourney.SelectUI.State;

using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class SelectStageUILogicTest : TestClass
{
    public SelectStageUILogicTest(Node testScene) : base(testScene) { }

    private static readonly bool[] Locks = { false, false, true, true };

    [Test]
    public void LockedStageCanBeReadButNotEntered()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        saveRepo.SetProgress(new ProgressData().Clear(StageId.Asteroid));
        int confirmed = 0;
        gameRepo.StageSelected += () => confirmed++;
        var logic = new SelectStageUILogic();
        logic.Set<IGameRepo>(gameRepo);
        logic.Set<IAppRepo>(appRepo);
        logic.Set<ISaveRepo>(saveRepo);
        logic.Set<IProgressRepo>(new ProgressRepo(saveRepo, appRepo));
        SelectStageUILogic.Output.Initialized list = default;
        SelectStageUILogic.Output.SelectionChanged selection = default;
        using var binding = logic.Bind();
        binding
            .OnOutput((in SelectStageUILogic.Output.Initialized o) => list = o)
            .OnOutput((in SelectStageUILogic.Output.SelectionChanged o) => selection = o);
        logic.Start<SelectStageUIState.Idle>();

        list.Rows.Select(row => row.Locked).ShouldBe(Locks);
        selection.SelectedIndex.ShouldBe(0);

        // 開いていないステージは、開く条件だけを見せる。背景は変えない
        logic.Input(new SelectStageUILogic.Input.StagePressed(2));
        selection.CanConfirm.ShouldBeFalse();
        selection.Info[0].Body.ShouldContain("星雲");
        logic.Input(new SelectStageUILogic.Input.ConfirmPressed());
        confirmed.ShouldBe(0);
        appRepo.Stage.Value.ShouldBe(StageId.Asteroid);

        logic.Input(new SelectStageUILogic.Input.StagePressed(1));
        selection.CanConfirm.ShouldBeTrue();
        appRepo.Stage.Value.ShouldBe(StageId.Nebula);
        logic.Input(new SelectStageUILogic.Input.ConfirmPressed());
        confirmed.ShouldBe(1);
        gameRepo.SelectedStage.ShouldBe(StageId.Nebula);
        logic.Dispose();
    }
}
