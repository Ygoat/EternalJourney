namespace EternalJourney.Options.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Research;
using Godot;
using Shouldly;

public class OptionsLogicTest : TestClass
{
    public OptionsLogicTest(Node testScene) : base(testScene) { }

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
        logic.Input(new OptionsPanelLogic.Input.Shown());
        shown.ShouldBe(ResearchPolicy.Attack);
        logic.Dispose();
    }
}
