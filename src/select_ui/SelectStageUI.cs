namespace EternalJourney.SelectUI;

using System;
using System.Collections.Generic;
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
/// ステージ選択UIインターフェース
/// </summary>
public interface ISelectStageUI : IControl
{
}

/// <summary>
/// ステージ選択UIクラス（表示とシグナルの中継のみ）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SelectStageUI : Control, ISelectStageUI
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ISelectStageUILogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// ステージのボタンの大きさ
    /// </summary>
    [Export]
    public Vector2 ButtonSize { get; set; } = new(290f, 250f);

    /// <summary>
    /// ステージのボタンの文字サイズ
    /// </summary>
    [Export]
    public int ButtonFontSize { get; set; } = 26;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// ステージのボタンを並べる場所
    /// </summary>
    [Node]
    public IGridContainer StageList { get; set; } = default!;

    [Node]
    public IInfoPanel InfoPanel { get; set; } = default!;

    [Node]
    public IButton ConfirmButton { get; set; } = default!;

    [Node]
    public IButton BackButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IGameRepo GameRepo => this.DependOn<IGameRepo>();

    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());

    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    private readonly List<Button> _buttons = new();

    public void Setup()
    {
        Logic = new SelectStageUILogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(GameRepo);
        Logic.Set(AppRepo);
        Logic.Set(SaveRepo);
        Logic.Set(ProgressRepo);
        Binding
            .OnOutput((in SelectStageUILogic.Output.Initialized output) => CreateButtons(output.Rows))
            .OnOutput((in SelectStageUILogic.Output.SelectionChanged output) =>
            {
                for (int i = 0; i < _buttons.Count; i++)
                {
                    _buttons[i].SetPressedNoSignal(i == output.SelectedIndex);
                }
                InfoPanel.SetEntries(output.Info);
                ConfirmButton.Disabled = !output.CanConfirm;
            });
        ConfirmButton.Pressed += OnConfirmPressed;
        BackButton.Pressed += OnBackPressed;
        Logic.Start<SelectStageUIState.Idle>();
    }

    private void CreateButtons(IReadOnlyList<SelectStageUILogic.StageRow> rows)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = rows[i].Label,
                Icon = GD.Load<Texture2D>(rows[i].ImagePath),
                ToggleMode = true,
                CustomMinimumSize = ButtonSize,
                ThemeTypeVariation = "TileButton",
                IconAlignment = HorizontalAlignment.Center,
                VerticalIconAlignment = VerticalAlignment.Top,
            };
            button.AddThemeFontSizeOverride("font_size", ButtonFontSize);
            // ボタンはこのノードと一緒に破棄されるため、購読解除は不要
            button.Pressed += () => Logic.Input(new SelectStageUILogic.Input.StagePressed(index));
            StageList.AddChild(button);
            TileLock.Apply(button, rows[i].Locked);
            _buttons.Add(button);
        }
    }

    private void OnConfirmPressed() => Logic.Input(new SelectStageUILogic.Input.ConfirmPressed());

    private void OnBackPressed() => Logic.Input(new SelectStageUILogic.Input.BackPressed());

    public void OnExitTree()
    {
        ConfirmButton.Pressed -= OnConfirmPressed;
        BackButton.Pressed -= OnBackPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
