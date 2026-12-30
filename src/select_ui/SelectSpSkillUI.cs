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
/// SPスキル選択UIインターフェース
/// </summary>
public interface ISelectSpSkillUI : IControl
{
}

/// <summary>
/// SPスキル選択UIクラス（表示とシグナルの中継のみ）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SelectSpSkillUI : Control, ISelectSpSkillUI
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ISelectSpSkillUILogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// SPスキルのタブとタイル
    /// </summary>
    [Node]
    public ITileTabs SpSkillTabs { get; set; } = default!;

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
        Logic = new SelectSpSkillUILogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(GameRepo);
        Logic.Set(ProgressRepo);
        Logic.Set(new Random());

        Binding
            .OnOutput((in SelectSpSkillUILogic.Output.Initialized output) => SpSkillTabs.Build(output.Sheet))
            .OnOutput((in SelectSpSkillUILogic.Output.TabChanged output) => SpSkillTabs.ShowTab(output.View))
            .OnOutput((in SelectSpSkillUILogic.Output.MarksChanged output) => SpSkillTabs.SetMarks(output.Marks))
            .OnOutput((in SelectSpSkillUILogic.Output.SelectionChanged output) =>
            {
                SpSkillTabs.SetSelected(output.Selected);
                InfoPanel.SetEntries(output.Info);
                ConfirmButton.Disabled = !output.CanConfirm;
            });

        SpSkillTabs.TabPressed += OnTabPressed;
        SpSkillTabs.PageTurned += OnPageTurned;
        SpSkillTabs.TileToggled += OnSpSkillToggled;
        ConfirmButton.Pressed += OnConfirmPressed;
        RandomButton.Pressed += OnRandomPressed;
        BackButton.Pressed += OnBackPressed;

        Logic.Start<SelectSpSkillUIState.Idle>();
    }

    private void OnTabPressed(int tab) => Logic.Input(new SelectSpSkillUILogic.Input.TabPressed(tab));

    private void OnPageTurned(int step) => Logic.Input(new SelectSpSkillUILogic.Input.PageTurned(step));

    private void OnSpSkillToggled(int index, bool pressed) => Logic.Input(new SelectSpSkillUILogic.Input.SpSkillToggled(index, pressed));

    private void OnConfirmPressed() => Logic.Input(new SelectSpSkillUILogic.Input.ConfirmPressed());

    private void OnRandomPressed() => Logic.Input(new SelectSpSkillUILogic.Input.RandomPressed());

    private void OnBackPressed() => Logic.Input(new SelectSpSkillUILogic.Input.BackPressed());

    public void OnExitTree()
    {
        SpSkillTabs.TabPressed -= OnTabPressed;
        SpSkillTabs.PageTurned -= OnPageTurned;
        SpSkillTabs.TileToggled -= OnSpSkillToggled;
        ConfirmButton.Pressed -= OnConfirmPressed;
        RandomButton.Pressed -= OnRandomPressed;
        BackButton.Pressed -= OnBackPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
