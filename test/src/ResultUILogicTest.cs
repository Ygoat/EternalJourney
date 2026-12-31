namespace EternalJourney.ResultUI.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Navigators;
using EternalJourney.Cores.Models.Progress;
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

    private static SaveRepo SaveWith(int cores, bool autoUpgrade)
    {
        var saveRepo = new SaveRepo();
        saveRepo.SetProgress(new ProgressData { Cores = cores });
        saveRepo.SetSettings(saveRepo.Settings with { AutoQuickUpgrade = autoUpgrade });
        return saveRepo;
    }

    /// <summary>
    /// クイック強化は、差分を確かめて OK を押したときだけ行う。確かめている間は秒読みを止める
    /// </summary>
    [Test]
    public void QuickUpgradeAsksBeforeSpendingCores()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        SaveRepo saveRepo = SaveWith(100, autoUpgrade: false);
        ResultUILogic logic = Create(gameRepo, appRepo, auto: true, restarts, saveRepo);
        ResultUILogic.Output.UpgradeInvited invited = default;
        ResultUILogic.UpgradeView? view = null;
        string countdown = "";
        logic.Bind()
            .OnOutput((in ResultUILogic.Output.UpgradeInvited o) => invited = o)
            .OnOutput((in ResultUILogic.Output.CountdownChanged o) => countdown = o.Text)
            .OnOutput((in ResultUILogic.Output.UpgradeShown o) => view = o.View);
        gameRepo.NotifyBattleEnded();
        invited.ShouldBe(new ResultUILogic.Output.UpgradeInvited(NavigatorGuidance.Upgrade, true));

        logic.Input(new ResultUILogic.Input.UpgradePressed());
        view!.Confirming.ShouldBeTrue();
        view.Rows.Count.ShouldBeGreaterThan(1);
        view.Rows[0].Level.ShouldBe("LV 0 → 1");
        countdown.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.Tick(100f));
        restarts.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.UpgradeCancelled());
        view.ShouldBeNull();
        saveRepo.Progress.Cores.ShouldBe(100);

        logic.Input(new ResultUILogic.Input.UpgradePressed());
        logic.Input(new ResultUILogic.Input.UpgradeConfirmed());
        view.ShouldBeNull();
        saveRepo.Progress.Levels.ShouldNotBeEmpty();
        // 使い切ったので、もう押せない
        invited.ShouldBe(new ResultUILogic.Output.UpgradeInvited(NavigatorGuidance.SaveCores, false));
        logic.Input(new ResultUILogic.Input.UpgradePressed());
        view.ShouldBeNull();
        restarts.ShouldBeEmpty();
        logic.Dispose();
    }

    /// <summary>
    /// 自動クイック強化は、秒読みの後に強化し、3秒見せてから次の戦闘へ移る（Auto モードでなくても進む）
    /// </summary>
    [Test]
    public void AutoQuickUpgradeShowsWhatChangedThenRedeploys()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        SaveRepo saveRepo = SaveWith(100, autoUpgrade: true);
        ResultUILogic logic = Create(gameRepo, appRepo, auto: false, restarts, saveRepo);
        ResultUILogic.UpgradeView? view = null;
        string countdown = "";
        logic.Bind()
            .OnOutput((in ResultUILogic.Output.CountdownChanged o) => countdown = o.Text)
            .OnOutput((in ResultUILogic.Output.UpgradeShown o) => view = o.View);
        gameRepo.NotifyBattleEnded();

        logic.Input(new ResultUILogic.Input.Tick(ResultUILogic.AUTO_REDEPLOY_DELAY - 0.1f));
        view.ShouldBeNull();
        saveRepo.Progress.Cores.ShouldBe(100);
        logic.Input(new ResultUILogic.Input.Tick(0.2f));
        view!.Title.ShouldBe("自動で強化しました");
        view.Confirming.ShouldBeFalse();
        countdown.ShouldBe("Next battle in 3");
        saveRepo.Progress.Cores.ShouldBeLessThan(100);

        logic.Input(new ResultUILogic.Input.Tick(ResultUILogic.AUTO_UPGRADED_TIME - 0.1f));
        restarts.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.Tick(0.2f));
        restarts.ShouldBe(new[] { GameEntry.LastLoadout });
        logic.Dispose();
    }

    [Test]
    public void AutoQuickUpgradeSkipsTheScreenWhenNothingCanBeUpgraded()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        ResultUILogic logic = Create(gameRepo, appRepo, auto: true, restarts, SaveWith(0, autoUpgrade: true));
        bool shown = false;
        logic.Bind().OnOutput((in ResultUILogic.Output.UpgradeShown _) => shown = true);
        gameRepo.NotifyBattleEnded();

        logic.Input(new ResultUILogic.Input.Tick(ResultUILogic.AUTO_REDEPLOY_DELAY + 0.1f));

        shown.ShouldBeFalse();
        restarts.ShouldBe(new[] { GameEntry.LastLoadout });
        logic.Dispose();
    }

    /// <summary>
    /// 自動クイック強化は結果の画面で切り替えられ、設定に残り、秒読みがその場で始まる・止まる
    /// </summary>
    [Test]
    public void AutoQuickUpgradeCanBeSwitchedOnTheResultScreen()
    {
        using var gameRepo = new GameRepo();
        using var appRepo = new AppRepo();
        var restarts = new List<GameEntry>();
        SaveRepo saveRepo = SaveWith(100, autoUpgrade: false);
        ResultUILogic logic = Create(gameRepo, appRepo, auto: false, restarts, saveRepo);
        ResultUILogic.Output.AutoUpgradeShown toggle = default;
        string countdown = "";
        logic.Bind()
            .OnOutput((in ResultUILogic.Output.AutoUpgradeShown o) => toggle = o)
            .OnOutput((in ResultUILogic.Output.CountdownChanged o) => countdown = o.Text);
        gameRepo.NotifyBattleEnded();
        toggle.ShouldBe(new ResultUILogic.Output.AutoUpgradeShown(false, "自動クイック強化 OFF", true));
        countdown.ShouldBeEmpty();

        logic.Input(new ResultUILogic.Input.AutoUpgradeToggled(true));
        toggle.ShouldBe(new ResultUILogic.Output.AutoUpgradeShown(true, "自動クイック強化 ON", true));
        saveRepo.Settings.AutoQuickUpgrade.ShouldBeTrue();
        countdown.ShouldBe("Next battle in 10");
        logic.Input(new ResultUILogic.Input.Tick(6f));

        logic.Input(new ResultUILogic.Input.AutoUpgradeToggled(false));
        saveRepo.Settings.AutoQuickUpgrade.ShouldBeFalse();
        countdown.ShouldBeEmpty();
        logic.Input(new ResultUILogic.Input.Tick(100f));
        restarts.ShouldBeEmpty();

        // 入れ直したら、秒読みは最初から
        logic.Input(new ResultUILogic.Input.AutoUpgradeToggled(true));
        logic.Input(new ResultUILogic.Input.Tick(9f));
        logic.State.ShouldBeOfType<ResultUIState.Showing>();
        logic.Input(new ResultUILogic.Input.Tick(2f));
        logic.State.ShouldBeOfType<ResultUIState.AutoUpgraded>();
        logic.Dispose();
    }

    [Test]
    public void DebugBattlesAreNotInvitedToUpgrade() =>
        ResultUILogic.ToInvitation(canUpgrade: true, debug: true)
            .ShouldBe(new ResultUILogic.Output.UpgradeInvited(null, false));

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

    [Test]
    public void DisplayShowsTheBestDamageAndDps()
    {
        ResultUILogic.Output.UpdateDisplay display = ResultUILogic.ToDisplay(
            new BattleResult(500, 125.4f, 30, 1, 4, MaxDamage: 12500f, MaxDps: 310.4f),
            new RecordOutcome(false, false, new PlayRecords()));

        display.Detail.ShouldEndWith("\nMax DMG 12.5K/min   Max DPS 310");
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
            new DamageShare("腐食", "", 60f, IsWeapon: false),
            new DamageShare("通常弾", "", 30f, IsWeapon: true),
            new DamageShare("SP スキル", "", 10f, IsWeapon: false),
        }, ReactionCount: 42, ReactionDamage: 180f);
        ResultUILogic.Output.DamageShown shown = ResultUILogic.ToDamage(report);

        shown.Rows.Count.ShouldBe(ResultUILogic.DAMAGE_ROWS);
        shown.Rows[0].Ratio.ShouldBe(1f);
        shown.Rows[0].Best.ShouldBeFalse();
        shown.Rows[1].ShouldBe(new ResultUILogic.DamageRow("レーザー", "", 0.6f, "30%", Best: true));
        shown.Rows[^1].Name.ShouldBe(ResultUILogic.OTHERS);
        shown.Rows[^1].Share.ShouldBe("4%");
        shown.Synergy.ShouldBe("掛け合わせ 42回 / 与ダメージの 18%");
        ResultUILogic.ToDamage(report with { ReactionDamage = 0f }).Synergy.ShouldBe("掛け合わせ 42回");
        ResultUILogic.ToDamage(report with { ReactionCount = 0 }).Synergy.ShouldContain("掛け合わせなし");
    }
}
