namespace EternalJourney.BuildPicker;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.InfoPanel;
using Godot;

/// <summary>
/// ビルドを1つ選ぶ画面のインターフェース
/// </summary>
public interface IBuildPicker : IControl
{
    /// <summary>
    /// 枠を押した
    /// </summary>
    event Action<int>? SlotPressed;

    /// <summary>
    /// 決めるボタンを押した
    /// </summary>
    event Action? ActionPressed;

    /// <summary>
    /// 戻るボタンを押した
    /// </summary>
    event Action? BackPressed;

    /// <summary>
    /// 枠を並べ直す
    /// </summary>
    void ShowSlots(IReadOnlyList<BuildSlotView> slots);

    /// <summary>
    /// 選んでいる枠と、その説明と、決めるボタンを表示する
    /// </summary>
    void ShowSelection(int selected, InfoEntry info, string actionText, bool canAct);
}

/// <summary>
/// ビルドを1つ選ぶ画面（出撃前と結果画面で使う。表示とボタンの中継のみ）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BuildPicker : Control, IBuildPicker
{
    public override void _Notification(int what) => this.Notify(what);

    #region Signals
    public event Action<int>? SlotPressed;

    public event Action? ActionPressed;

    public event Action? BackPressed;
    #endregion Signals

    #region Exports
    /// <summary>
    /// 画面の見出し
    /// </summary>
    [Export]
    public string Title { get; set; } = "";
    #endregion Exports

    #region Nodes
    [Node]
    public ILabel TitleLabel { get; set; } = default!;

    [Node]
    public IBuildList BuildList { get; set; } = default!;

    [Node]
    public IInfoPanel InfoPanel { get; set; } = default!;

    [Node]
    public IButton PickerBackButton { get; set; } = default!;

    [Node]
    public IButton PickerActionButton { get; set; } = default!;
    #endregion Nodes

    public void OnReady()
    {
        TitleLabel.Text = Title;
        BuildList.SlotPressed += OnSlotPressed;
        PickerActionButton.Pressed += OnActionPressed;
        PickerBackButton.Pressed += OnBackPressed;
    }

    public void ShowSlots(IReadOnlyList<BuildSlotView> slots) => BuildList.ShowSlots(slots);

    public void ShowSelection(int selected, InfoEntry info, string actionText, bool canAct)
    {
        BuildList.Select(selected);
        InfoPanel.SetEntries(new[] { info });
        PickerActionButton.Text = actionText;
        PickerActionButton.Disabled = !canAct;
    }

    private void OnSlotPressed(int index) => SlotPressed?.Invoke(index);

    private void OnActionPressed() => ActionPressed?.Invoke();

    private void OnBackPressed() => BackPressed?.Invoke();

    public void OnExitTree()
    {
        BuildList.SlotPressed -= OnSlotPressed;
        PickerActionButton.Pressed -= OnActionPressed;
        PickerBackButton.Pressed -= OnBackPressed;
    }
}
