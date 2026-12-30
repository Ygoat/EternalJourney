namespace EternalJourney.BuildEditor.State;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Game.Domain;
using EternalJourney.SelectUI.State;
using Godot;
using Shouldly;

public class BuildEditorLogicTest : TestClass
{
    public BuildEditorLogicTest(Node testScene) : base(testScene) { }

    private static readonly WeaponType[] Weapons = { WeaponType.Laser, WeaponType.Normal, WeaponType.Laser, WeaponType.Flame };

    private static readonly BuildStep[] Forward =
        { BuildStep.Stage, BuildStep.Weapon, BuildStep.Skill, BuildStep.SpSkill, BuildStep.Crew };

    private readonly List<BuildStep> _steps = new();

    private bool _open;

    private BuildEditorLogic Create(AppRepo appRepo, SaveRepo saveRepo, GameRepo gameRepo)
    {
        _steps.Clear();
        _open = false;
        var logic = new BuildEditorLogic();
        logic.Set<IAppRepo>(appRepo);
        logic.Set<ISaveRepo>(saveRepo);
        logic.Set<IGameRepo>(gameRepo);
        logic.Bind()
            .OnOutput((in BuildEditorLogic.Output.Opened _) => _open = true)
            .OnOutput((in BuildEditorLogic.Output.StepShown o) => _steps.Add(o.Step))
            .OnOutput((in BuildEditorLogic.Output.Closed _) => _open = false);
        logic.Start<BuildEditorState.Closed>();
        return logic;
    }

    /// <summary>
    /// ステージからクルーまで順に選ぶと、頼まれた枠に保存して閉じる
    /// </summary>
    [Test]
    public void ChoosingEverythingSavesToTheRequestedSlot()
    {
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        using var gameRepo = new GameRepo();
        BuildEditorLogic logic = Create(appRepo, saveRepo, gameRepo);
        appRepo.SetStage(StageId.Nebula);

        appRepo.RequestBuildEdit(6);
        _open.ShouldBeTrue();
        appRepo.SetStage(StageId.Asteroid);
        gameRepo.NotifyStageSelected();
        gameRepo.SetSelectedWeapons(Weapons);
        gameRepo.NotifyWeaponSelected();
        gameRepo.NotifySkillSelected();
        gameRepo.NotifySpSkillSelected();
        saveRepo.Builds.ShouldAllBe(build => build == null);
        gameRepo.NotifyCrewSelected();

        _steps.ShouldBe(Forward);
        _open.ShouldBeFalse();
        saveRepo.Builds[6]!.Weapons.ShouldBe(Weapons);
        saveRepo.Loadout.ShouldBeNull();
        // 選んでいる間に変わった背景は元に戻る
        appRepo.Stage.Value.ShouldBe(StageId.Nebula);
        logic.Dispose();
    }

    /// <summary>
    /// 戻ると1つ前の画面、最初の画面から戻ると何も変えずに閉じる
    /// </summary>
    [Test]
    public void BackingOutChangesNothing()
    {
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        using var gameRepo = new GameRepo();
        Loadout before = gameRepo.ToLoadout();
        saveRepo.SetBuild(0, before);
        BuildEditorLogic logic = Create(appRepo, saveRepo, gameRepo);
        appRepo.RequestBuildEdit(0);
        gameRepo.Draft.ShouldBe(before);
        gameRepo.NotifyStageSelected();
        gameRepo.SetSelectedWeapons(Weapons);
        gameRepo.NotifyWeaponSelected();

        gameRepo.RequestBack();
        _steps.Last().ShouldBe(BuildStep.Weapon);
        gameRepo.RequestBack();
        _steps.Last().ShouldBe(BuildStep.Stage);
        gameRepo.RequestBack();
        _open.ShouldBeFalse();
        saveRepo.Builds[0].ShouldBe(before);

        // 空の枠を開くと、前に開いた枠の中身は残っていない
        appRepo.RequestBuildEdit(1);
        gameRepo.Draft.ShouldBeNull();
        logic.Dispose();
    }

    /// <summary>
    /// 編成し直すときは、今の中身を選んだ状態から始まる
    /// </summary>
    [Test]
    public void SelectScreensStartFromTheDraft()
    {
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        using var gameRepo = new GameRepo();
        using ProgressRepo progress = TestProgress.Fresh();
        gameRepo.SetDraft(gameRepo.ToLoadout() with { Weapons = Weapons });

        var weapons = new SelectWeaponUILogic();
        weapons.Set<IGameRepo>(gameRepo);
        weapons.Set<IProgressRepo>(progress);
        SelectWeaponUILogic.Output.SelectionChanged shown = default;
        weapons.Bind().OnOutput((in SelectWeaponUILogic.Output.SelectionChanged o) => shown = o);
        weapons.Start<SelectWeaponUIState.Idle>();
        shown.CanConfirm.ShouldBeTrue();
        gameRepo.SetSelectedWeapons(WeaponCatalog.DefaultLoadout);
        weapons.Input(new SelectWeaponUILogic.Input.ConfirmPressed());
        gameRepo.SelectedWeapons.ShouldBe(Weapons);

        var crew = new SelectCrewUILogic();
        crew.Set<IGameRepo>(gameRepo);
        crew.Set<IProgressRepo>(progress);
        SelectCrewUILogic.Output.SelectionChanged crewShown = default;
        crew.Bind().OnOutput((in SelectCrewUILogic.Output.SelectionChanged o) => crewShown = o);
        crew.Start<SelectCrewUIState.Idle>();
        crewShown.CanConfirm.ShouldBeTrue();
        weapons.Dispose();
        crew.Dispose();
    }
}
