namespace EternalJourney.Game.State;

using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class GameLogicBackTest : TestClass
{
    public GameLogicBackTest(Node testScene) : base(testScene) { }

    [Test]
    public void BackReturnsToPreviousSelectScreen()
    {
        using var repo = new GameRepo();
        using var appRepo = new AppRepo();
        var logic = new GameLogic();
        logic.Set<IGameRepo>(repo);
        logic.Set<IAppRepo>(appRepo);
        logic.Set<ISaveRepo>(new SaveRepo());
        int skillScreenShown = 0;
        using var binding = logic.Bind();
        binding.OnOutput((in GameLogic.Output.ShowSelectSkill _) => skillScreenShown++);
        logic.Start<GameState.SelectWeaponPhase>();

        repo.NotifyWeaponSelected();
        repo.NotifySkillSelected();
        repo.NotifySpSkillSelected();
        logic.State.ShouldBeOfType<GameState.SelectCrewPhase>();

        repo.RequestBack();
        logic.State.ShouldBeOfType<GameState.SelectSpSkillPhase>();
        repo.RequestBack();
        logic.State.ShouldBeOfType<GameState.SelectSkillPhase>();
        repo.RequestBack();
        logic.State.ShouldBeOfType<GameState.SelectWeaponPhase>();
        repo.RequestBack();
        logic.State.ShouldBeOfType<GameState.SelectStagePhase>();
        repo.NotifyStageSelected();
        logic.State.ShouldBeOfType<GameState.SelectWeaponPhase>();
        repo.NotifyWeaponSelected();
        // 戻ってきたときもスキル選択画面を出し直す
        skillScreenShown.ShouldBe(3);
        logic.Dispose();
    }

    [Test]
    public void BackFromFirstScreenRequestsTitle()
    {
        using var repo = new GameRepo();
        using var appRepo = new AppRepo();
        var logic = new GameLogic();
        logic.Set<IGameRepo>(repo);
        logic.Set<IAppRepo>(appRepo);
        logic.Set<ISaveRepo>(new SaveRepo());
        int titleRequested = 0;
        appRepo.GoToMenuRequested += () => titleRequested++;
        logic.Start<GameState.SelectStagePhase>();

        repo.RequestBack();

        titleRequested.ShouldBe(1);
        logic.State.ShouldBeOfType<GameState.SelectStagePhase>();
        logic.Dispose();
    }
}
