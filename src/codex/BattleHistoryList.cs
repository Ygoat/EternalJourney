namespace EternalJourney.Codex;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Codex.State;
using Godot;

/// <summary>
/// 戦歴の一覧インターフェース
/// </summary>
public interface IBattleHistoryList : IVBoxContainer
{
    /// <summary>
    /// 行を選んだ
    /// </summary>
    event Action<int>? RowPressed;

    /// <summary>
    /// 行を並べ直す
    /// </summary>
    void ShowRows(IReadOnlyList<CodexLogic.BattleRowView> rows);

    /// <summary>
    /// 選んでいる行を目立たせる（なければ -1）
    /// </summary>
    void Select(int index);
}

/// <summary>
/// 戦歴の一覧（左にステージと日時、右にスコアと時間を並べたボタン。表示とボタンの中継のみ）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BattleHistoryList : VBoxContainer, IBattleHistoryList
{
    public override void _Notification(int what) => this.Notify(what);

    #region Signals
    public event Action<int>? RowPressed;
    #endregion Signals

    #region Exports
    /// <summary>
    /// 1行の高さ（px）
    /// </summary>
    [Export]
    public float RowHeight { get; set; } = 104f;

    /// <summary>
    /// ステージとスコアの文字サイズ
    /// </summary>
    [Export]
    public int MainSize { get; set; } = 30;

    /// <summary>
    /// 日時と時間の文字サイズ
    /// </summary>
    [Export]
    public int DetailSize { get; set; } = 24;
    #endregion Exports

    /// <summary>
    /// 行の中身を縁から離す距離（px）
    /// </summary>
    private const int INSET = 18;

    private static readonly Color DetailColor = new(0.6f, 0.9f, 1f);

    private static readonly Color BestColor = new(1f, 0.84f, 0.3f);

    private static readonly Color OutlineColor = new(0.02f, 0.05f, 0.14f);

    private readonly List<Button> _buttons = new();

    public void ShowRows(IReadOnlyList<CodexLogic.BattleRowView> rows)
    {
        foreach (Button button in _buttons)
        {
            RemoveChild(button);
            button.QueueFree();
        }
        _buttons.Clear();
        for (int i = 0; i < rows.Count; i++)
        {
            Button button = CreateButton(i, rows[i]);
            AddChild(button);
            _buttons.Add(button);
        }
    }

    public void Select(int index)
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            _buttons[i].SetPressedNoSignal(i == index);
        }
    }

    private Button CreateButton(int index, CodexLogic.BattleRowView row)
    {
        var button = new Button
        {
            Name = $"Battle{index}",
            ToggleMode = true,
            CustomMinimumSize = new Vector2(0f, RowHeight),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ThemeTypeVariation = "TileButton",
            // なぞったときに一覧を送れるようにする
            MouseFilter = MouseFilterEnum.Pass,
        };
        // ボタンはこのノードと一緒に破棄されるため、購読解除は不要
        button.Pressed += () => RowPressed?.Invoke(index);

        var content = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, INSET);
        button.AddChild(content);
        content.AddChild(CreateColumn(HorizontalAlignment.Left, (row.Stage, Colors.White), (row.Date, DetailColor)));
        content.AddChild(CreateColumn(
            HorizontalAlignment.Right, (row.Score, row.Best ? BestColor : Colors.White), (row.Detail, DetailColor)));
        return button;
    }

    private VBoxContainer CreateColumn(HorizontalAlignment alignment, (string Text, Color Color) main, (string Text, Color Color) detail)
    {
        var column = new VBoxContainer
        {
            Alignment = AlignmentMode.Center,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        column.AddThemeConstantOverride("separation", 0);
        column.AddChild(CreateLabel(main.Text, main.Color, MainSize, alignment));
        column.AddChild(CreateLabel(detail.Text, detail.Color, DetailSize, alignment));
        return column;
    }

    private static Label CreateLabel(string text, Color color, int fontSize, HorizontalAlignment alignment)
    {
        var label = new Label { Text = text, HorizontalAlignment = alignment, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        // 選んで明るくなった枠の上でも読めるように縁取る
        label.AddThemeColorOverride("font_outline_color", OutlineColor);
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }
}
