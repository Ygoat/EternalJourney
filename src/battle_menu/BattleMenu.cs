namespace EternalJourney.BattleMenu;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleMenu.State;
using EternalJourney.InfoPanel;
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
    public IButton SystemTab { get; set; } = default!;

    [Node]
    public IButton BattleTab { get; set; } = default!;

    /// <summary>
    /// 設定と、バトルをやめる操作のページ
    /// </summary>
    [Node]
    public IControl SystemPage { get; set; } = default!;

    /// <summary>
    /// 研究で得た効果の一覧のページ
    /// </summary>
    [Node]
    public IInfoPanel ResearchList { get; set; } = default!;

    [Node]
    public IButton ResumeButton { get; set; } = default!;

    [Node]
    public IButton TitleButton { get; set; } = default!;

    [Node]
    public IButton ResultButton { get; set; } = default!;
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
            .OnOutput((in BattleMenuLogic.Output.Hidden _) => SetOverlayVisible(false))
            .OnOutput((in BattleMenuLogic.Output.Closed _) => SetOverlayVisible(false))
            .OnOutput((in BattleMenuLogic.Output.Opened _) => SetOverlayVisible(true))
            .OnOutput((in BattleMenuLogic.Output.TabChanged output) => ShowTab(output.Tab))
            .OnOutput((in BattleMenuLogic.Output.ResearchShown output) => ResearchList.SetEntries(output.Entries));

        SystemTab.Pressed += OnSystemTabPressed;
        BattleTab.Pressed += OnBattleTabPressed;
        ResumeButton.Pressed += OnResumePressed;
        TitleButton.Pressed += OnTitlePressed;
        ResultButton.Pressed += OnResultPressed;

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

    private void ShowTab(BattleMenuTab tab)
    {
        SystemTab.SetPressedNoSignal(tab == BattleMenuTab.System);
        BattleTab.SetPressedNoSignal(tab == BattleMenuTab.Battle);
        SystemPage.Visible = tab == BattleMenuTab.System;
        ResearchList.Visible = tab == BattleMenuTab.Battle;
    }

    private void OnSystemTabPressed() => Logic.Input(new BattleMenuLogic.Input.TabPressed(BattleMenuTab.System));

    private void OnBattleTabPressed() => Logic.Input(new BattleMenuLogic.Input.TabPressed(BattleMenuTab.Battle));

    private void OnResumePressed() => Logic.Input(new BattleMenuLogic.Input.ResumePressed());

    private void OnTitlePressed() => Logic.Input(new BattleMenuLogic.Input.TitlePressed());

    private void OnResultPressed() => Logic.Input(new BattleMenuLogic.Input.ResultPressed());

    public void OnExitTree()
    {
        SystemTab.Pressed -= OnSystemTabPressed;
        BattleTab.Pressed -= OnBattleTabPressed;
        ResumeButton.Pressed -= OnResumePressed;
        TitleButton.Pressed -= OnTitlePressed;
        ResultButton.Pressed -= OnResultPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
