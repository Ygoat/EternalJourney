namespace EternalJourney.ResultUI.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class ResultUILogicTest : TestClass
{
    public ResultUILogicTest(Node testScene) : base(testScene) { }

    private static ResultUILogic Create(GameRepo gameRepo, AppRepo appRepo, bool auto, List<GameEntry> restarts, SaveRepo? saves = null)
    {
        SaveRepo saveRepo = saves ?? new SaveRepo();
        saveRepo.SetSettings(saveRepo.Settings with { AutoMode = auto });
        appRepo.GameRestartRequested += restarts.Add;
        var logic = new ResultUILogic();
        logic.Set<IGameRepo>(gameRepo);
        logic.Set<IAppRepo>(appRepo);
        logic.Set<ISaveRepo>(saveRepo);
        logic.Set<IProgressRepo>(new ProgressRepo(saveRepo, appRepo));
        logic.Start<ResultUIState.Waiting>();
        return logic;
    }

    [Test]
    public void AutoRedeploysOnceAfterDelay()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        ResultUILogic logic = Create(gameRepo, appRepo, auto: true, restarts);
        // 結果が出るまでは秒読みしない
        logic.Input(new ResultUILogic.Input.Tick(100f));
        gameRepo.NotifyBattleEnded();

        logic.Input(new ResultUILogic.Input.Tick(ResultUILogic.AUTO_REDEPLOY_DELAY - 0.1f));
        restarts.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.Tick(0.2f));
        logic.Input(new ResultUILogic.Input.Tick(10f));
        logic.Input(new ResultUILogic.Input.RetryPressed());

        restarts.ShouldBe(new[] { GameEntry.LastLoadout });
        logic.Dispose();
    }

    [Test]
    public void ManualModeWaitsForButton()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        ResultUILogic logic = Create(gameRepo, appRepo, auto: false, restarts);
        gameRepo.NotifyBattleEnded();

        logic.Input(new ResultUILogic.Input.Tick(100f));
        restarts.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.LoadoutPressed());

        restarts.ShouldBe(new[] { GameEntry.SelectLoadout });
        logic.Dispose();
    }

    [Test]
    public void TitleStopsCountdown()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        int title = 0;
        appRepo.GoToMenuRequested += () => title++;
        ResultUILogic logic = Create(gameRepo, appRepo, auto: true, restarts);
        gameRepo.NotifyBattleEnded();

        logic.Input(new ResultUILogic.Input.TitlePressed());
        logic.Input(new ResultUILogic.Input.Tick(100f));

        title.ShouldBe(1);
        restarts.ShouldBeEmpty();
        logic.Dispose();
    }

    [Test]
    public void HangarStopsCountdownUntilClosed()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        int opened = 0;
        appRepo.HangarRequested += () => opened++;
        ResultUILogic logic = Create(gameRepo, appRepo, auto: true, restarts);
        gameRepo.NotifyBattleEnded();
        logic.Input(new ResultUILogic.Input.Tick(ResultUILogic.AUTO_REDEPLOY_DELAY - 1f));

        logic.Input(new ResultUILogic.Input.HangarPressed());
        opened.ShouldBe(1);
        logic.Input(new ResultUILogic.Input.Tick(100f));
        restarts.ShouldBeEmpty();

        // 閉じると、秒読みは最初から
        appRepo.NotifyHangarClosed();
        logic.Input(new ResultUILogic.Input.Tick(ResultUILogic.AUTO_REDEPLOY_DELAY - 0.5f));
        restarts.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.Tick(1f));
        restarts.ShouldBe(new[] { GameEntry.LastLoadout });
        logic.Dispose();
    }

    /// <summary>
    /// 結果画面から、今の構成を枠に保存できる。選んでいる間は秒読みを止める
    /// </summary>
    [Test]
    public void BuildCanBeSavedToASlot()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        var saveRepo = new SaveRepo();
        saveRepo.SetLoadout(gameRepo.ToLoadout());
        saveRepo.SetBuild(0, gameRepo.ToLoadout() with { CommanderId = 2 });
        ResultUILogic logic = Create(gameRepo, appRepo, auto: true, restarts, saveRepo);
        ResultUILogic.Output.SaveChanged button = default;
        ResultUILogic.Output.SlotChanged slot = default;
        bool open = false;
        logic.Bind()
            .OnOutput((in ResultUILogic.Output.SaveChanged o) => button = o)
            .OnOutput((in ResultUILogic.Output.SlotChanged o) => slot = o)
            .OnOutput((in ResultUILogic.Output.SlotsShown o) => open = o.Visible);
        gameRepo.NotifyBattleEnded();
        button.ShouldBe(new ResultUILogic.Output.SaveChanged("ビルドを保存", true));

        // 空いている枠から選び始め、中身のある枠は上書きになる
        logic.Input(new ResultUILogic.Input.SavePressed());
        open.ShouldBeTrue();
        slot.Slot.ShouldBe(1);
        slot.ActionText.ShouldBe("保存する");
        logic.Input(new ResultUILogic.Input.SlotSelected(0));
        slot.ActionText.ShouldBe("上書きする");
        logic.Input(new ResultUILogic.Input.Tick(100f));
        restarts.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.SaveCancelled());
        open.ShouldBeFalse();
        saveRepo.Builds[1].ShouldBeNull();

        logic.Input(new ResultUILogic.Input.SavePressed());
        logic.Input(new ResultUILogic.Input.SlotSelected(4));
        logic.Input(new ResultUILogic.Input.SaveConfirmed());
        open.ShouldBeFalse();
        saveRepo.Builds[4]!.SameAs(saveRepo.Loadout!).ShouldBeTrue();
        button.Text.ShouldBe("保存済み: ビルド 5");
        logic.Input(new ResultUILogic.Input.Tick(ResultUILogic.AUTO_REDEPLOY_DELAY + 1f));
        restarts.Count.ShouldBe(1);
        logic.Dispose();
    }

    [Test]
    public void DebugBattlesCannotBeSavedAsABuild()
    {
        var saveRepo = new SaveRepo();
        saveRepo.SetLoadout(new GameRepo().ToLoadout());
        ResultUILogic.ToSave(saveRepo, debug: true).CanSave.ShouldBeFalse();
        ResultUILogic.ToSave(new SaveRepo(), debug: false).CanSave.ShouldBeFalse();
    }

    [Test]
    public void CoresAreShownExceptInDebugMode()
    {
        ResultUILogic.ToCores(35, 1250, debug: false).ShouldBe(
            new ResultUILogic.Output.CoresChanged("コア +35（所持 1,250）", true));
        ResultUILogic.ToCores(0, 1250, debug: true).CanOpenHangar.ShouldBeFalse();
    }

    [Test]
    public void NewStageIsAnnounced()
    {
        ResultUILogic.StageOpenedText(null).ShouldBeEmpty();
        ResultUILogic.StageOpenedText(StageCatalog.Get(StageId.Nebula)).ShouldContain("星雲");
    }

    [Test]
    public void DisplayShowsTimeInMinutesAndBest()
    {
        var records = new PlayRecords { BestScore = 900, BestTimeSeconds = 200f };
        ResultUILogic.Output.UpdateDisplay display = ResultUILogic.ToDisplay(
            new BattleResult(500, 125.4f, 30, 1, 4), new RecordOutcome(false, false, records));

        display.Time.ShouldBe("Time: 02:05");
        display.Best.ShouldBe("Best: 900   03:20");
        display.NewRecord.ShouldBeFalse();
    }

    /// <summary>
    /// 与ダメージの内訳は多い順に並べ、一番働いた武器を目立たせる
    /// </summary>
    [Test]
    public void DamageBreakdownRanksSourcesAndHighlightsTheBestWeapon()
    {
        ResultUILogic.ToDamage(null).Rows.ShouldBeEmpty();

        var report = new DamageReport(new[]
        {
            new DamageShare("敵の誘爆", "", 500f, IsWeapon: false),
            new DamageShare("レーザー", "", 300f, IsWeapon: true),
            new DamageShare("火炎", "", 100f, IsWeapon: true),
            new DamageShare("毒", "", 60f, IsWeapon: false),
            new DamageShare("通常弾", "", 30f, IsWeapon: true),
            new DamageShare("SP スキル", "", 10f, IsWeapon: false),
        }, SynergyCount: 42, SynergyDamage: 180f);
        ResultUILogic.Output.DamageShown shown = ResultUILogic.ToDamage(report);

        shown.Rows.Count.ShouldBe(ResultUILogic.DAMAGE_ROWS);
        shown.Rows[0].Ratio.ShouldBe(1f);
        shown.Rows[0].Best.ShouldBeFalse();
        shown.Rows[1].ShouldBe(new ResultUILogic.DamageRow("レーザー", "", 0.6f, "30%", Best: true));
        shown.Rows[^1].Name.ShouldBe(ResultUILogic.OTHERS);
        shown.Rows[^1].Share.ShouldBe("4%");
        shown.Synergy.ShouldBe("相乗効果 42回 / 与ダメージの 18% を上乗せ");
        ResultUILogic.ToDamage(report with { SynergyCount = 0 }).Synergy.ShouldContain("相乗効果なし");
    }
}
