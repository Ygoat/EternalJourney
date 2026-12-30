namespace EternalJourney.Game.State;

using System.Linq;
using Chickensoft.GoDotTest;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Audio;
using EternalJourney.Cores.Models.Launch;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class GameLogicEntryTest : TestClass
{
    public GameLogicEntryTest(Node testScene) : base(testScene) { }

    private static readonly WeaponType[] Weapons = Enumerable.Repeat(WeaponType.Cold, 4).ToArray();

    private static GameLogic Create(GameRepo gameRepo, AppRepo appRepo, SaveRepo saveRepo)
    {
        var logic = new GameLogic();
        logic.Set<IGameRepo>(gameRepo);
        logic.Set<IAppRepo>(appRepo);
        logic.Set<ISaveRepo>(saveRepo);
        logic.Set<IProgressRepo>(new ProgressRepo(saveRepo, appRepo));
        logic.Start<GameState.Booting>();
        logic.Input(new GameLogic.Input.Begin());
        return logic;
    }

    private static void SelectAll(GameRepo repo)
    {
        repo.NotifyStageSelected();
        repo.SetSelectedWeapons(Weapons);
        repo.NotifyWeaponSelected();
        repo.NotifySkillSelected();
        repo.NotifySpSkillSelected();
        repo.NotifyCrewSelected();
    }

    [Test]
    public void LoadoutIsSavedAndReusedByQuickLaunch()
    {
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        using (var first = new GameRepo())
        {
            GameLogic logic = Create(first, appRepo, saveRepo);
            logic.State.ShouldBeOfType<GameState.SelectStagePhase>();
            SelectAll(first);
            logic.Dispose();
        }

        using var second = new GameRepo();
        appRepo.SetEntry(GameEntry.LastLoadout);
        GameLogic quick = Create(second, appRepo, saveRepo);

        quick.State.ShouldBeOfType<GameState.BattleInitPhase>();
        second.SelectedWeapons.ShouldBe(Weapons);
        second.SelectedWorkers.Count.ShouldBe(4);
        quick.Dispose();
    }

    [Test]
    public void QuickLaunchWithoutSaveFallsBackToSelect()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        appRepo.SetEntry(GameEntry.LastLoadout);
        GameLogic logic = Create(gameRepo, appRepo, new SaveRepo());
        logic.State.ShouldBeOfType<GameState.SelectStagePhase>();
        logic.Dispose();
    }

    [Test]
    public void DebugLoadoutIsReusedButNotSaved()
    {
        using var appRepo = new AppRepo();
        appRepo.StartDebugMode();
        var saveRepo = new SaveRepo();
        using (var first = new GameRepo())
        {
            GameLogic logic = Create(first, appRepo, saveRepo);
            SelectAll(first);
            logic.Dispose();
        }
        saveRepo.Loadout.ShouldBeNull();

        using var second = new GameRepo();
        appRepo.SetEntry(GameEntry.LastLoadout);
        GameLogic quick = Create(second, appRepo, saveRepo);
        quick.State.ShouldBeOfType<GameState.BattleInitPhase>();
        second.SelectedWeapons.ShouldBe(Weapons);
        quick.Dispose();

        appRepo.OnMainMenuEntered();
        appRepo.DebugLoadout.ShouldBeNull();
    }

    [Test]
    public void ResultIsRecordedExceptInDebugMode()
    {
        foreach (bool debug in new[] { false, true })
        {
            using var gameRepo = new GameRepo();
            using var appRepo = new AppRepo();
            var saveRepo = new SaveRepo();
            if (debug)
            {
                appRepo.StartDebugMode();
            }
            GameLogic logic = Create(gameRepo, appRepo, saveRepo);
            SelectAll(gameRepo);
            gameRepo.NotifyBattleInitialized();
            logic.State.ShouldBeOfType<GameState.LaunchPhase>();
            gameRepo.NotifyLaunchFinished();
            logic.State.ShouldBeOfType<GameState.BattleRunningPhase>();
            appRepo.Bgm.Value.ShouldBe(BgmTrack.Battle);
            gameRepo.SaveResult(new BattleResult(100, 10f, 1, 0, 1));
            gameRepo.NotifyGameOver();

            saveRepo.Records.TotalBattles.ShouldBe(debug ? 0 : 1);
            gameRepo.Outcome.IsBestScore.ShouldBe(!debug);
            gameRepo.Reward.Cores.ShouldBe(debug ? 0 : 3);
            saveRepo.Progress.Cores.ShouldBe(debug ? 0 : 3);
            logic.Dispose();
        }
    }

    [Test]
    public void SunkShipCrashesNearbyAndNextLaunchStartsThere()
    {
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        using var gameRepo = new GameRepo();
        GameLogic logic = Create(gameRepo, appRepo, saveRepo);
        LaunchScene? crash = null;
        using LogicBlock.Binding binding = logic.Bind();
        binding.OnOutput((in GameLogic.Output.PlayCrashMovie o) => crash = o.Scene);
        SelectAll(gameRepo);
        gameRepo.NotifyBattleInitialized();
        gameRepo.NotifyLaunchFinished();
        gameRepo.SaveResult(new BattleResult(100, 10f, 1, 0, 1, Sunk: true));
        gameRepo.NotifyGameOver();
        logic.State.ShouldBeOfType<GameState.CrashPhase>();
        CrashSite site = saveRepo.CrashSite.ShouldNotBeNull();
        crash.ShouldBe(CrashCatalog.CrashSceneOf(site));
        gameRepo.NotifyCrashFinished();
        logic.State.ShouldBeOfType<GameState.BattleEndingPhase>();
        logic.Dispose();

        // 次の出撃は不時着した場所から。飛び立てば、その次はふだんの出撃に戻る
        for (int i = 0; i < 2; i++)
        {
            using var next = new GameRepo();
            LaunchScene? launch = null;
            GameLogic again = Create(next, appRepo, saveRepo);
            using LogicBlock.Binding againBinding = again.Bind();
            againBinding.OnOutput((in GameLogic.Output.PlayLaunchMovie o) => launch = o.Scene);
            SelectAll(next);
            next.NotifyBattleInitialized();
            CrashCatalog.SiteOf(launch.ShouldNotBeNull()).ShouldBe(i == 0 ? site : null);
            saveRepo.CrashSite.ShouldBeNull();
            again.Dispose();
        }
    }
}
