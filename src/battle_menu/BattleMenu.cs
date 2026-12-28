namespace EternalJourney.BattleMenu;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleMenu.State;
using EternalJourney.Cores.Models.Research;
using Godot;

/// <summary>
/// バトルメニューインターフェース
/// </summary>
public interface IBattleMenu : ICanvasLayer
{
}

/// <summary>
/// バトルメニュー（表示とボタンの中継のみ。判断は BattleMenuLogic が行う。開くボタンはバトルUIにある）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BattleMenu : CanvasLayer, IBattleMenu
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IBattleMenuLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 開閉アニメーションの時間（秒）
    /// </summary>
    [Export]
    public float FadeDuration { get; set; } = 0.15f;
    #endregion Exports

    #region Nodes
    [Node]
    public Control Overlay { get; set; } = default!;

    [Node]
    public IButton ResumeButton { get; set; } = default!;

    [Node]
    public IButton TitleButton { get; set; } = default!;

    [Node]
    public IButton ResultButton { get; set; } = default!;

    [Node]
    public IHSlider VolumeSlider { get; set; } = default!;

    [Node]
    public ILabel VolumeValue { get; set; } = default!;

    [Node]
    public IHSlider BgmSlider { get; set; } = default!;

    [Node]
    public ILabel BgmValue { get; set; } = default!;

    [Node]
    public IButton PolicyBalanced { get; set; } = default!;

    [Node]
    public IButton PolicyAttack { get; set; } = default!;

    [Node]
    public IButton PolicyDefense { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());
    #endregion Dependencies

    private Tween? _fade;

    public void Setup()
    {
        Logic = new BattleMenuLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Logic.Set(AppRepo);
        Logic.Set(SaveRepo);

        Binding
            .OnOutput((in BattleMenuLogic.Output.Hidden _) => SetOverlayVisible(false))
            .OnOutput((in BattleMenuLogic.Output.Closed _) => SetOverlayVisible(false))
            .OnOutput((in BattleMenuLogic.Output.Opened output) =>
            {
                VolumeSlider.SetValueNoSignal(output.Volume);
                VolumeValue.Text = output.VolumeText;
                BgmSlider.SetValueNoSignal(output.BgmVolume);
                BgmValue.Text = output.BgmVolumeText;
                SetOverlayVisible(true);
            })
            .OnOutput((in BattleMenuLogic.Output.VolumeChanged output) =>
            {
                VolumeSlider.SetValueNoSignal(output.Volume);
                VolumeValue.Text = output.VolumeText;
            })
            .OnOutput((in BattleMenuLogic.Output.BgmVolumeChanged output) =>
            {
                BgmSlider.SetValueNoSignal(output.Volume);
                BgmValue.Text = output.VolumeText;
            })
            .OnOutput((in BattleMenuLogic.Output.PolicyChanged output) =>
            {
                PolicyBalanced.SetPressedNoSignal(output.Policy == ResearchPolicy.Balanced);
                PolicyAttack.SetPressedNoSignal(output.Policy == ResearchPolicy.Attack);
                PolicyDefense.SetPressedNoSignal(output.Policy == ResearchPolicy.Defense);
            });

        ResumeButton.Pressed += OnResumePressed;
        TitleButton.Pressed += OnTitlePressed;
        ResultButton.Pressed += OnResultPressed;
        VolumeSlider.ValueChanged += OnVolumeChanged;
        BgmSlider.ValueChanged += OnBgmVolumeChanged;
        PolicyBalanced.Pressed += OnBalancedPressed;
        PolicyAttack.Pressed += OnAttackPressed;
        PolicyDefense.Pressed += OnDefensePressed;

        Logic.Start<BattleMenuState.Waiting>();
    }

    /// <summary>
    /// メニューを軽くフェードさせて開閉する
    /// </summary>
    private void SetOverlayVisible(bool visible)
    {
        _fade?.Kill();
        if (!visible)
        {
            Overlay.Visible = false;
            return;
        }
        Overlay.Visible = true;
        Overlay.Modulate = new Color(1f, 1f, 1f, 0f);
        _fade = CreateTween();
        _fade.TweenProperty(Overlay, "modulate:a", 1f, FadeDuration);
    }

    private void OnBalancedPressed() => Logic.Input(new BattleMenuLogic.Input.PolicySelected(ResearchPolicy.Balanced));

    private void OnAttackPressed() => Logic.Input(new BattleMenuLogic.Input.PolicySelected(ResearchPolicy.Attack));

    private void OnDefensePressed() => Logic.Input(new BattleMenuLogic.Input.PolicySelected(ResearchPolicy.Defense));

    private void OnResumePressed() => Logic.Input(new BattleMenuLogic.Input.ResumePressed());

    private void OnTitlePressed() => Logic.Input(new BattleMenuLogic.Input.TitlePressed());

    private void OnResultPressed() => Logic.Input(new BattleMenuLogic.Input.ResultPressed());

    private void OnVolumeChanged(double value) => Logic.Input(new BattleMenuLogic.Input.VolumeChanged((float)value));

    private void OnBgmVolumeChanged(double value) => Logic.Input(new BattleMenuLogic.Input.BgmVolumeChanged((float)value));

    public void OnExitTree()
    {
        ResumeButton.Pressed -= OnResumePressed;
        TitleButton.Pressed -= OnTitlePressed;
        ResultButton.Pressed -= OnResultPressed;
        VolumeSlider.ValueChanged -= OnVolumeChanged;
        BgmSlider.ValueChanged -= OnBgmVolumeChanged;
        PolicyBalanced.Pressed -= OnBalancedPressed;
        PolicyAttack.Pressed -= OnAttackPressed;
        PolicyDefense.Pressed -= OnDefensePressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
