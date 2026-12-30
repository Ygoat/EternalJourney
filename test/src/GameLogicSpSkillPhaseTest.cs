namespace EternalJourney.Game.State;

using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class GameLogicSpSkillPhaseTest : TestClass
{
    public GameLogicSpSkillPhaseTest(Node testScene) : base(testScene) { }

    [Test]
    public void SelectionGoesWeaponSkillSpCrewThenBattle()
    {
        using var repo = new GameRepo();
        using var appRepo = new AppRepo();
        var logic = new GameLogic();
        logic.Set<IAppRepo>(appRepo);
        logic.Set<IGameRepo>(repo);
        logic.Set<ISaveRepo>(new SaveRepo());
        int spScreenShown = 0;
        using var binding = logic.Bind();
        binding.OnOutput((in GameLogic.Output.ShowSelectSpSkill _) => spScreenShown++);
        logic.Start<GameState.SelectWeaponPhase>();

        // 武器を先に決め、それに合うスキルとSPを選ぶ
        repo.NotifyWeaponSelected();
        logic.State.ShouldBeOfType<GameState.SelectSkillPhase>();

        repo.NotifySkillSelected();
        logic.State.ShouldBeOfType<GameState.SelectSpSkillPhase>();
        spScreenShown.ShouldBe(1);

        repo.NotifySpSkillSelected();
        logic.State.ShouldBeOfType<GameState.SelectCrewPhase>();

        repo.NotifyCrewSelected();
        logic.State.ShouldBeOfType<GameState.BattleInitPhase>();
        logic.Dispose();
    }
}
