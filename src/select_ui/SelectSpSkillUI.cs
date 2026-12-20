namespace EternalJourney.SelectUI;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Game.Domain;
using EternalJourney.InfoPanel;
using EternalJourney.SelectUI.State;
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
    /// SPスキルのボタンを並べる場所（ボタンはカタログの数だけ作る）
    /// </summary>
    [Node]
    public IGridContainer SpSkillList { get; set; } = default!;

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
    #endregion Dependencies

    /// <summary>
    /// ボタンごとのトグルハンドラ（解除用に保持する）
    /// </summary>
    /// <summary>
    /// SPスキルのボタンの大きさ
    /// </summary>
    [Export]
    public Vector2 ButtonSize { get; set; } = new(136f, 136f);

    /// <summary>
    /// SPスキルのボタンの文字サイズ
    /// </summary>
    [Export]
    public int ButtonFontSize { get; set; } = 22;

    /// <summary>
    /// アイコンの最大幅（px）
    /// </summary>
    [Export]
    public int IconMaxWidth { get; set; } = 64;

    private readonly List<Button> _buttons = new();

    public void Setup()
    {
        Logic = new SelectSpSkillUILogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(GameRepo);
        Logic.Set(new Random());

        Binding
            .OnOutput((in SelectSpSkillUILogic.Output.Initialized output) => CreateButtons(output.Names, output.Icons))
            .OnOutput((in SelectSpSkillUILogic.Output.SelectionChanged output) =>
            {
                for (int i = 0; i < _buttons.Count; i++)
                {
                    _buttons[i].SetPressedNoSignal(i == output.SelectedIndex);
                }
                InfoPanel.SetEntries(output.Info);
                ConfirmButton.Disabled = !output.CanConfirm;
            });

        ConfirmButton.Pressed += OnConfirmPressed;
        RandomButton.Pressed += OnRandomPressed;
        BackButton.Pressed += OnBackPressed;

        Logic.Start<SelectSpSkillUIState.Idle>();
    }

    /// <summary>
    /// SPスキルのトグルボタンをカタログの数だけ並べる（押下状態はロジックの出力で決める）
    /// </summary>
    private void CreateButtons(IReadOnlyList<string> names, IReadOnlyList<string> icons)
    {
        _buttons.Clear();
        foreach (Node child in SpSkillList.GetChildren())
        {
            SpSkillList.RemoveChild(child);
            child.QueueFree();
        }
        for (int i = 0; i < names.Count; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = names[i],
                Icon = i < icons.Count ? GD.Load<Texture2D>(icons[i]) : null,
                ToggleMode = true,
                CustomMinimumSize = ButtonSize,
                IconAlignment = HorizontalAlignment.Center,
                VerticalIconAlignment = VerticalAlignment.Top,
                ExpandIcon = true,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            button.AddThemeFontSizeOverride("font_size", ButtonFontSize);
            button.AddThemeConstantOverride("icon_max_width", IconMaxWidth);
            // ボタンはこのノードと一緒に破棄されるため、購読解除は不要
            button.Toggled += pressed => Logic.Input(new SelectSpSkillUILogic.Input.SpSkillToggled(index, pressed));
            SpSkillList.AddChild(button);
            _buttons.Add(button);
        }
    }

    private void OnConfirmPressed() => Logic.Input(new SelectSpSkillUILogic.Input.ConfirmPressed());

    private void OnRandomPressed() => Logic.Input(new SelectSpSkillUILogic.Input.RandomPressed());

    private void OnBackPressed() => Logic.Input(new SelectSpSkillUILogic.Input.BackPressed());

    public void OnExitTree()
    {
        ConfirmButton.Pressed -= OnConfirmPressed;
        RandomButton.Pressed -= OnRandomPressed;
        BackButton.Pressed -= OnBackPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
