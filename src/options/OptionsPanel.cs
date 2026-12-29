namespace EternalJourney.Options;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Options.State;
using Godot;

/// <summary>
/// 設定の中身のインターフェース
/// </summary>
public interface IOptionsPanel : IVBoxContainer
{
}

/// <summary>
/// 設定の中身（音量のスライダーと、Auto モードの方針）。タイトルのオプションとバトルメニューに置く
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class OptionsPanel : VBoxContainer, IOptionsPanel
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IOptionsPanelLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    [Node]
    public IHSlider MasterSlider { get; set; } = default!;

    [Node]
    public ILabel MasterValue { get; set; } = default!;

    [Node]
    public IHSlider BgmSlider { get; set; } = default!;

    [Node]
    public ILabel BgmValue { get; set; } = default!;

    [Node]
    public IHSlider SeSlider { get; set; } = default!;

    [Node]
    public ILabel SeValue { get; set; } = default!;

    [Node]
    public IButton PolicyBalanced { get; set; } = default!;

    [Node]
    public IButton PolicyAttack { get; set; } = default!;

    [Node]
    public IButton PolicyDefense { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());
    #endregion Dependencies

    public void Setup()
    {
        Logic = new OptionsPanelLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(AppRepo);
        Logic.Set(SaveRepo);

        Binding
            .OnOutput((in OptionsPanelLogic.Output.VolumeShown output) =>
            {
                (IHSlider slider, ILabel label) = output.Kind switch
                {
                    VolumeKind.Master => (MasterSlider, MasterValue),
                    VolumeKind.Bgm => (BgmSlider, BgmValue),
                    _ => (SeSlider, SeValue),
                };
                slider.SetValueNoSignal(output.Volume);
                label.Text = output.Text;
            })
            .OnOutput((in OptionsPanelLogic.Output.PolicyShown output) =>
            {
                PolicyBalanced.SetPressedNoSignal(output.Policy == ResearchPolicy.Balanced);
                PolicyAttack.SetPressedNoSignal(output.Policy == ResearchPolicy.Attack);
                PolicyDefense.SetPressedNoSignal(output.Policy == ResearchPolicy.Defense);
            });

        MasterSlider.ValueChanged += OnMasterChanged;
        BgmSlider.ValueChanged += OnBgmChanged;
        SeSlider.ValueChanged += OnSeChanged;
        PolicyBalanced.Pressed += OnBalancedPressed;
        PolicyAttack.Pressed += OnAttackPressed;
        PolicyDefense.Pressed += OnDefensePressed;

        Logic.Start<OptionsPanelState.Active>();
        // Start より前に Input しないよう、ここで購読する
        VisibilityChanged += OnVisibilityChanged;
    }

    private void OnMasterChanged(double value) => ChangeVolume(VolumeKind.Master, value);

    private void OnBgmChanged(double value) => ChangeVolume(VolumeKind.Bgm, value);

    private void OnSeChanged(double value) => ChangeVolume(VolumeKind.Se, value);

    private void ChangeVolume(VolumeKind kind, double value) =>
        Logic.Input(new OptionsPanelLogic.Input.VolumeChanged(kind, (float)value));

    private void OnBalancedPressed() => Logic.Input(new OptionsPanelLogic.Input.PolicySelected(ResearchPolicy.Balanced));

    private void OnAttackPressed() => Logic.Input(new OptionsPanelLogic.Input.PolicySelected(ResearchPolicy.Attack));

    private void OnDefensePressed() => Logic.Input(new OptionsPanelLogic.Input.PolicySelected(ResearchPolicy.Defense));

    private void OnVisibilityChanged()
    {
        if (IsVisibleInTree())
        {
            Logic.Input(new OptionsPanelLogic.Input.Shown());
        }
    }

    public void OnExitTree()
    {
        VisibilityChanged -= OnVisibilityChanged;
        MasterSlider.ValueChanged -= OnMasterChanged;
        BgmSlider.ValueChanged -= OnBgmChanged;
        SeSlider.ValueChanged -= OnSeChanged;
        PolicyBalanced.Pressed -= OnBalancedPressed;
        PolicyAttack.Pressed -= OnAttackPressed;
        PolicyDefense.Pressed -= OnDefensePressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
