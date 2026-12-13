namespace EternalJourney.BattleMenu;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleMenu.State;
using Godot;

/// <summary>
/// バトルメニューインターフェース
/// </summary>
public interface IBattleMenu : ICanvasLayer
{
}

/// <summary>
/// バトルメニュー（表示とボタンの中継のみ。判断は BattleMenuLogic が行う）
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
    public IButton MenuButton { get; set; } = default!;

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
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());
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

        Binding
            .OnOutput((in BattleMenuLogic.Output.Hidden _) =>
            {
                MenuButton.Visible = false;
                SetOverlayVisible(false);
            })
            .OnOutput((in BattleMenuLogic.Output.Closed _) =>
            {
                MenuButton.Visible = true;
                SetOverlayVisible(false);
            })
            .OnOutput((in BattleMenuLogic.Output.Opened output) =>
            {
                VolumeSlider.SetValueNoSignal(output.Volume);
                VolumeValue.Text = output.VolumeText;
                SetOverlayVisible(true);
            })
            .OnOutput((in BattleMenuLogic.Output.VolumeChanged output) =>
            {
                VolumeSlider.SetValueNoSignal(output.Volume);
                VolumeValue.Text = output.VolumeText;
            });

        MenuButton.Pressed += OnMenuPressed;
        ResumeButton.Pressed += OnResumePressed;
        TitleButton.Pressed += OnTitlePressed;
        ResultButton.Pressed += OnResultPressed;
        VolumeSlider.ValueChanged += OnVolumeChanged;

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

    private void OnMenuPressed() => Logic.Input(new BattleMenuLogic.Input.MenuPressed());

    private void OnResumePressed() => Logic.Input(new BattleMenuLogic.Input.ResumePressed());

    private void OnTitlePressed() => Logic.Input(new BattleMenuLogic.Input.TitlePressed());

    private void OnResultPressed() => Logic.Input(new BattleMenuLogic.Input.ResultPressed());

    private void OnVolumeChanged(double value) => Logic.Input(new BattleMenuLogic.Input.VolumeChanged((float)value));

    public void OnExitTree()
    {
        MenuButton.Pressed -= OnMenuPressed;
        ResumeButton.Pressed -= OnResumePressed;
        TitleButton.Pressed -= OnTitlePressed;
        ResultButton.Pressed -= OnResultPressed;
        VolumeSlider.ValueChanged -= OnVolumeChanged;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
