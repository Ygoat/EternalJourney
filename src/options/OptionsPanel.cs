namespace EternalJourney.Options;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Display;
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

    [Node]
    public IButton AutoUpgradeOn { get; set; } = default!;

    [Node]
    public IButton AutoUpgradeOff { get; set; } = default!;

    /// <summary>
    /// 選んでいる画面の大きさ
    /// </summary>
    [Node]
    public ILabel WindowSizeValue { get; set; } = default!;

    /// <summary>
    /// 画面の大きさのボタンを並べる所
    /// </summary>
    [Node]
    public HBoxContainer WindowSizeRow { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());
    #endregion Dependencies

    /// <summary>
    /// 画面の大きさのボタン（WindowSize の順）
    /// </summary>
    private readonly List<Button> _windowSizes = new();

    public void Setup()
    {
        Logic = new OptionsPanelLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(AppRepo);
        Logic.Set(SaveRepo);

        BuildWindowSizes();
        Binding
            .OnOutput((in OptionsPanelLogic.Output.WindowSizeShown output) =>
            {
                WindowSizeValue.Text = output.Text;
                for (int i = 0; i < _windowSizes.Count; i++)
                {
                    _windowSizes[i].SetPressedNoSignal(i == (int)output.Size);
                    _windowSizes[i].Disabled = !output.Available[i];
                }
            })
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
            })
            .OnOutput((in OptionsPanelLogic.Output.AutoUpgradeShown output) =>
            {
                AutoUpgradeOn.SetPressedNoSignal(output.Enabled);
                AutoUpgradeOff.SetPressedNoSignal(!output.Enabled);
            });

        MasterSlider.ValueChanged += OnMasterChanged;
        BgmSlider.ValueChanged += OnBgmChanged;
        SeSlider.ValueChanged += OnSeChanged;
        PolicyBalanced.Pressed += OnBalancedPressed;
        PolicyAttack.Pressed += OnAttackPressed;
        PolicyDefense.Pressed += OnDefensePressed;
        AutoUpgradeOn.Pressed += OnAutoUpgradeOnPressed;
        AutoUpgradeOff.Pressed += OnAutoUpgradeOffPressed;

        Logic.Start<OptionsPanelState.Active>();
        // Start より前に Input しないよう、ここで購読する
        VisibilityChanged += OnVisibilityChanged;
    }

    private void BuildWindowSizes()
    {
        foreach (WindowSizeDefinition def in WindowSizes.All)
        {
            var button = new Button
            {
                Name = $"Window{def.Size}",
                Text = def.Name,
                ToggleMode = true,
                ThemeTypeVariation = "SlimButton",
                CustomMinimumSize = new Vector2(0f, 60f),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            button.AddThemeFontSizeOverride("font_size", 28);
            // ボタンはこのノードと一緒に破棄されるため、購読解除は不要
            button.Pressed += () => Logic.Input(new OptionsPanelLogic.Input.WindowSizeSelected(def.Size));
            WindowSizeRow.AddChild(button);
            _windowSizes.Add(button);
        }
    }

    private void OnMasterChanged(double value) => ChangeVolume(VolumeKind.Master, value);

    private void OnBgmChanged(double value) => ChangeVolume(VolumeKind.Bgm, value);

    private void OnSeChanged(double value) => ChangeVolume(VolumeKind.Se, value);

    private void ChangeVolume(VolumeKind kind, double value) =>
        Logic.Input(new OptionsPanelLogic.Input.VolumeChanged(kind, (float)value));

    private void OnBalancedPressed() => Logic.Input(new OptionsPanelLogic.Input.PolicySelected(ResearchPolicy.Balanced));

    private void OnAttackPressed() => Logic.Input(new OptionsPanelLogic.Input.PolicySelected(ResearchPolicy.Attack));

    private void OnDefensePressed() => Logic.Input(new OptionsPanelLogic.Input.PolicySelected(ResearchPolicy.Defense));

    private void OnAutoUpgradeOnPressed() => Logic.Input(new OptionsPanelLogic.Input.AutoUpgradeSelected(true));

    private void OnAutoUpgradeOffPressed() => Logic.Input(new OptionsPanelLogic.Input.AutoUpgradeSelected(false));

    private void OnVisibilityChanged()
    {
        if (IsVisibleInTree())
        {
            Vector2I usable = DisplayServer.ScreenGetUsableRect().Size;
            Logic.Input(new OptionsPanelLogic.Input.Shown(usable.X, usable.Y));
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
        AutoUpgradeOn.Pressed -= OnAutoUpgradeOnPressed;
        AutoUpgradeOff.Pressed -= OnAutoUpgradeOffPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
