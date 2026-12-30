namespace EternalJourney.SelectUI;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Game.Domain;
using EternalJourney.InfoPanel;
using EternalJourney.SelectUI.State;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// スキル選択UIインターフェース
/// </summary>
public interface ISelectSkillUI : IControl
{
}

/// <summary>
/// スキル選択UIクラス（表示とシグナルの中継のみ。選択の判断は SelectSkillUILogic が行う）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SelectSkillUI : Control, ISelectSkillUI
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ISelectSkillUILogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// スキルのタブとタイル
    /// </summary>
    [Node]
    public ITileTabs SkillTabs { get; set; } = default!;

    [Node]
    public IButton SelectButton { get; set; } = default!;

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
    #endregion Dependencies

    public void Setup()
    {
        Logic = new SelectSkillUILogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(GameRepo);
        Logic.Set(new Random());

        Binding
            .OnOutput((in SelectSkillUILogic.Output.Initialized output) => SkillTabs.Build(output.Sheet))
            .OnOutput((in SelectSkillUILogic.Output.TabChanged output) => SkillTabs.ShowTab(output.View))
            .OnOutput((in SelectSkillUILogic.Output.MarksChanged output) => SkillTabs.SetMarks(output.Marks))
            .OnOutput((in SelectSkillUILogic.Output.SelectionChanged output) =>
            {
                SkillTabs.SetSelected(output.Selected);
                InfoPanel.SetEntries(output.Info);
                SelectButton.Disabled = !output.CanConfirm;
            });

        SkillTabs.TabPressed += OnTabPressed;
        SkillTabs.PageTurned += OnPageTurned;
        SkillTabs.TileToggled += OnSkillToggled;
        SelectButton.Pressed += OnSelectPressed;
        RandomButton.Pressed += OnRandomPressed;
        BackButton.Pressed += OnBackPressed;

        Logic.Start<SelectSkillUIState.Idle>();
    }

    private void OnTabPressed(int tab) => Logic.Input(new SelectSkillUILogic.Input.TabPressed(tab));

    private void OnPageTurned(int step) => Logic.Input(new SelectSkillUILogic.Input.PageTurned(step));

    private void OnSkillToggled(int index, bool pressed) => Logic.Input(new SelectSkillUILogic.Input.SkillToggled(index, pressed));

    private void OnSelectPressed() => Logic.Input(new SelectSkillUILogic.Input.SelectButtonPressed());

    private void OnRandomPressed() => Logic.Input(new SelectSkillUILogic.Input.RandomPressed());

    private void OnBackPressed() => Logic.Input(new SelectSkillUILogic.Input.BackPressed());

    public void OnExitTree()
    {
        SkillTabs.TabPressed -= OnTabPressed;
        SkillTabs.PageTurned -= OnPageTurned;
        SkillTabs.TileToggled -= OnSkillToggled;
        SelectButton.Pressed -= OnSelectPressed;
        RandomButton.Pressed -= OnRandomPressed;
        BackButton.Pressed -= OnBackPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
