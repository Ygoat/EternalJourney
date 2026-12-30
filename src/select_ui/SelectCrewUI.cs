namespace EternalJourney.SelectUI;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Game.Domain;
using EternalJourney.InfoPanel;
using EternalJourney.SelectUI.State;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// クルー選択UIインターフェース
/// </summary>
public interface ISelectCrewUI : IControl
{
}

/// <summary>
/// クルー選択UIクラス（表示とシグナルの中継のみ）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SelectCrewUI : Control, ISelectCrewUI
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ISelectCrewUILogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// クルーのタブとタイル
    /// </summary>
    [Node]
    public ITileTabs CrewTabs { get; set; } = default!;

    [Node]
    public IButton ConfirmButton { get; set; } = default!;

    [Node]
    public IButton RandomButton { get; set; } = default!;

    [Node]
    public IInfoPanel InfoPanel { get; set; } = default!;

    [Node]
    public IButton BackButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IGameRepo GameRepo => this.DependOn<IGameRepo>();

    /// <summary>
    /// 進み具合リポジトリ
    /// </summary>
    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    public void Setup()
    {
        Logic = new SelectCrewUILogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(GameRepo);
        Logic.Set(ProgressRepo);
        Logic.Set(new Random());

        Binding
            .OnOutput((in SelectCrewUILogic.Output.Initialized output) => CrewTabs.Build(output.Sheet))
            .OnOutput((in SelectCrewUILogic.Output.TabChanged output) => CrewTabs.ShowTab(output.View))
            .OnOutput((in SelectCrewUILogic.Output.SelectionChanged output) =>
            {
                CrewTabs.SetSelected(output.Selected);
                InfoPanel.SetEntries(output.Info);
                ConfirmButton.Disabled = !output.CanConfirm;
            });

        CrewTabs.TabPressed += OnTabPressed;
        CrewTabs.PageTurned += OnPageTurned;
        CrewTabs.TileToggled += OnCrewToggled;
        ConfirmButton.Pressed += OnConfirmPressed;
        RandomButton.Pressed += OnRandomPressed;
        BackButton.Pressed += OnBackPressed;
        Logic.Start<SelectCrewUIState.Idle>();
    }

    private void OnTabPressed(int tab) => Logic.Input(new SelectCrewUILogic.Input.TabPressed(tab));

    private void OnPageTurned(int step) => Logic.Input(new SelectCrewUILogic.Input.PageTurned(step));

    private void OnCrewToggled(int index, bool pressed) => Logic.Input(new SelectCrewUILogic.Input.CrewToggled(index, pressed));

    private void OnConfirmPressed() => Logic.Input(new SelectCrewUILogic.Input.ConfirmPressed());

    private void OnRandomPressed() => Logic.Input(new SelectCrewUILogic.Input.RandomPressed());

    private void OnBackPressed() => Logic.Input(new SelectCrewUILogic.Input.BackPressed());

    public void OnExitTree()
    {
        CrewTabs.TabPressed -= OnTabPressed;
        CrewTabs.PageTurned -= OnPageTurned;
        CrewTabs.TileToggled -= OnCrewToggled;
        ConfirmButton.Pressed -= OnConfirmPressed;
        RandomButton.Pressed -= OnRandomPressed;
        BackButton.Pressed -= OnBackPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
