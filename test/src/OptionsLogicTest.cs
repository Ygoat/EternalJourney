namespace EternalJourney.Options.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Display;
using EternalJourney.Cores.Models.Research;
using Godot;
using Shouldly;

public class OptionsLogicTest : TestClass
{
    public OptionsLogicTest(Node testScene) : base(testScene) { }

    private static readonly bool[] FitsFullHd = { true, true, false, false, true };

    private static (OptionsPanelLogic Logic, Dictionary<VolumeKind, string> Shown) CreatePanel(AppRepo appRepo, ISaveRepo saveRepo)
    {
        var logic = new OptionsPanelLogic();
        var shown = new Dictionary<VolumeKind, string>();
        logic.Set<IAppRepo>(appRepo);
        logic.Set(saveRepo);
        logic.Bind().OnOutput((in OptionsPanelLogic.Output.VolumeShown o) => shown[o.Kind] = o.Text);
        logic.Start<OptionsPanelState.Active>();
        return (logic, shown);
    }

    [Test]
    public void RequestOpensAndCloseReturns()
    {
        using var appRepo = new AppRepo();
        var logic = new OptionsLogic();
        logic.Set<IAppRepo>(appRepo);
        bool visible = true;
        logic.Bind().OnOutput((in OptionsLogic.Output.VisibilityChanged o) => visible = o.Visible);
        logic.Start<OptionsState.Closed>();
        visible.ShouldBeFalse();

        appRepo.RequestOptions();
        visible.ShouldBeTrue();
        logic.Input(new OptionsLogic.Input.ClosePressed());
        visible.ShouldBeFalse();
        appRepo.RequestOptions();
        visible.ShouldBeTrue();
        logic.Dispose();
    }

    /// <summary>
    /// データの消去は、2回続けて確かめてから行う
    /// </summary>
    [Test]
    public void ErasingAsksTwiceBeforeAnythingIsLost()
    {
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        saveRepo.RecordBattle(new Cores.Models.Save.BattleResult(700, 65f, 1, 0, 2));
        saveRepo.SetSettings(saveRepo.Settings with { BgmVolume = 0.3f });
        using var progress = new ProgressRepo(saveRepo, appRepo);
        var logic = new OptionsLogic();
        logic.Set<IAppRepo>(appRepo);
        logic.Set<IProgressRepo>(progress);
        OptionsLogic.ErasePrompt? prompt = null;
        string notice = "";
        logic.Bind()
            .OnOutput((in OptionsLogic.Output.PromptChanged o) => prompt = o.Prompt)
            .OnOutput((in OptionsLogic.Output.NoticeChanged o) => notice = o.Text);
        logic.Start<OptionsState.Closed>();
        appRepo.RequestOptions();

        // どちらの確認でやめても、何も消えない
        logic.Input(new OptionsLogic.Input.ErasePressed());
        prompt!.Question.ShouldBe("良いですか？");
        logic.Input(new OptionsLogic.Input.Cancelled());
        prompt.ShouldBeNull();
        logic.Input(new OptionsLogic.Input.ErasePressed());
        logic.Input(new OptionsLogic.Input.Confirmed());
        prompt!.Question.ShouldBe("後悔はないですか？");
        logic.Input(new OptionsLogic.Input.Cancelled());
        saveRepo.Records.TotalBattles.ShouldBe(1);
        notice.ShouldBeEmpty();

        logic.Input(new OptionsLogic.Input.ErasePressed());
        logic.Input(new OptionsLogic.Input.Confirmed());
        logic.Input(new OptionsLogic.Input.Confirmed());
        saveRepo.Records.TotalBattles.ShouldBe(0);
        saveRepo.Loadout.ShouldBeNull();
        saveRepo.Settings.BgmVolume.ShouldBe(0.3f);
        prompt.ShouldBeNull();
        notice.ShouldBe(OptionsLogic.ERASED_NOTICE);

        // 開き直したら、知らせは残っていない
        logic.Input(new OptionsLogic.Input.ClosePressed());
        appRepo.RequestOptions();
        notice.ShouldBeEmpty();
        logic.Dispose();
    }

    [Test]
    public void AutoQuickUpgradeCanBeSwitched()
    {
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        (OptionsPanelLogic logic, _) = CreatePanel(appRepo, saveRepo);
        bool? shown = null;
        logic.Bind().OnOutput((in OptionsPanelLogic.Output.AutoUpgradeShown o) => shown = o.Enabled);

        // 最初は切ってある
        logic.Input(new OptionsPanelLogic.Input.Shown(1920, 1080));
        shown.ShouldBe(false);
        logic.Input(new OptionsPanelLogic.Input.AutoUpgradeSelected(true));
        shown.ShouldBe(true);
        saveRepo.Settings.AutoQuickUpgrade.ShouldBeTrue();
        logic.Input(new OptionsPanelLogic.Input.AutoUpgradeSelected(false));
        shown.ShouldBe(false);
        saveRepo.Settings.AutoQuickUpgrade.ShouldBeFalse();
        logic.Dispose();
    }

    [Test]
    public void VolumesAreIndependentAndClamped()
    {
        using var appRepo = new AppRepo();
        appRepo.SetSeVolume(0.6f);
        (OptionsPanelLogic logic, Dictionary<VolumeKind, string> shown) = CreatePanel(appRepo, new SaveRepo());
        // 開いた時点の音量を表示する
        shown[VolumeKind.Se].ShouldBe("60%");

        logic.Input(new OptionsPanelLogic.Input.VolumeChanged(VolumeKind.Se, 0.25f));
        logic.Input(new OptionsPanelLogic.Input.VolumeChanged(VolumeKind.Bgm, 0f));
        logic.Input(new OptionsPanelLogic.Input.VolumeChanged(VolumeKind.Master, 1.7f));

        appRepo.SeVolume.Value.ShouldBe(0.25f);
        appRepo.BgmVolume.Value.ShouldBe(0f);
        appRepo.MasterVolume.Value.ShouldBe(1f);
        shown[VolumeKind.Se].ShouldBe("25%");
        shown[VolumeKind.Bgm].ShouldBe("0%");
        shown[VolumeKind.Master].ShouldBe("100%");
        logic.Dispose();
    }

    /// <summary>
    /// 画面の大きさは、モニターに収まるものだけを選べる
    /// </summary>
    [Test]
    public void WindowSizeIsAppliedAndLimitedToTheScreen()
    {
        using var appRepo = new AppRepo();
        (OptionsPanelLogic logic, _) = CreatePanel(appRepo, new SaveRepo());
        OptionsPanelLogic.Output.WindowSizeShown shown = default;
        logic.Bind().OnOutput((in OptionsPanelLogic.Output.WindowSizeShown o) => shown = o);

        logic.Input(new OptionsPanelLogic.Input.Shown(1920, 1040));
        shown.Available.ShouldBe(FitsFullHd);
        logic.Input(new OptionsPanelLogic.Input.Shown(3840, 2080));
        shown.Available.ShouldAllBe(available => available);

        logic.Input(new OptionsPanelLogic.Input.WindowSizeSelected(WindowSize.Medium));
        appRepo.WindowSize.Value.ShouldBe(WindowSize.Medium);
        shown.Text.ShouldBe("540 x 960");
        logic.Input(new OptionsPanelLogic.Input.WindowSizeSelected(WindowSize.Fullscreen));
        shown.Text.ShouldBe("全画面");
        logic.Dispose();
    }

    [Test]
    public void PolicyIsSavedAndReloadedWhenShown()
    {
        using var appRepo = new AppRepo();
        var saveRepo = new SaveRepo();
        (OptionsPanelLogic logic, _) = CreatePanel(appRepo, saveRepo);
        ResearchPolicy? shown = null;
        logic.Bind().OnOutput((in OptionsPanelLogic.Output.PolicyShown o) => shown = o.Policy);

        logic.Input(new OptionsPanelLogic.Input.PolicySelected(ResearchPolicy.Defense));
        shown.ShouldBe(ResearchPolicy.Defense);
        saveRepo.Settings.ResearchPolicy.ShouldBe(ResearchPolicy.Defense);

        // もう一方の設定画面で変えた方針も、表示し直したときに反映する
        saveRepo.SetSettings(saveRepo.Settings with { ResearchPolicy = ResearchPolicy.Attack });
        logic.Input(new OptionsPanelLogic.Input.Shown(1920, 1040));
        shown.ShouldBe(ResearchPolicy.Attack);
        logic.Dispose();
    }
}
