namespace EternalJourney.BuildPicker;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Ui;
using Godot;

/// <summary>
/// ビルドの枠の一覧のインターフェース
/// </summary>
public interface IBuildList : IGridContainer
{
    /// <summary>
    /// 枠を押した
    /// </summary>
    event Action<int>? SlotPressed;

    /// <summary>
    /// 枠を並べ直す
    /// </summary>
    void ShowSlots(IReadOnlyList<BuildSlotView> slots);

    /// <summary>
    /// 選んでいる枠を目立たせる（なければ -1）
    /// </summary>
    void Select(int index);
}

/// <summary>
/// ビルドの枠を2列に並べる一覧（格納庫・出撃前・結果画面で使う。表示とボタンの中継のみ）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BuildList : GridContainer, IBuildList
{
    public override void _Notification(int what) => this.Notify(what);

    #region Signals
    public event Action<int>? SlotPressed;
    #endregion Signals

    #region Exports
    /// <summary>
    /// 枠の高さ
    /// </summary>
    [Export]
    public float SlotHeight { get; set; } = 158f;

    /// <summary>
    /// 絵1つ分の広さ
    /// </summary>
    [Export]
    public Vector2 IconSize { get; set; } = new(56f, 60f);

    /// <summary>
    /// 名前の文字サイズ
    /// </summary>
    [Export]
    public int NameSize { get; set; } = 28;

    /// <summary>
    /// ステージの文字サイズ
    /// </summary>
    [Export]
    public int DetailSize { get; set; } = 22;
    #endregion Exports

    /// <summary>
    /// 枠の中身を縁から離す距離（px）
    /// </summary>
    private const int INSET = 16;

    private static readonly Color DetailColor = new(0.6f, 0.9f, 1f);

    private static readonly Color EmptyColor = new(0.72f, 0.78f, 0.92f);

    private static readonly Color OutlineColor = new(0.02f, 0.05f, 0.14f);

    private readonly List<Button> _buttons = new();

    public void ShowSlots(IReadOnlyList<BuildSlotView> slots)
    {
        foreach (Button button in _buttons)
        {
            RemoveChild(button);
            button.QueueFree();
        }
        _buttons.Clear();
        for (int i = 0; i < slots.Count; i++)
        {
            Button button = CreateButton(i, slots[i]);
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

    private Button CreateButton(int index, BuildSlotView slot)
    {
        var button = new Button
        {
            Name = $"Slot{index}",
            ToggleMode = true,
            CustomMinimumSize = new Vector2(0f, SlotHeight),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ThemeTypeVariation = "BayButton",
            // なぞったときに一覧を送れるようにする
            MouseFilter = MouseFilterEnum.Pass,
        };
        // ボタンはこのノードと一緒に破棄されるため、購読解除は不要
        button.Pressed += () => SlotPressed?.Invoke(index);

        // 上に名前とステージ、下に武器の絵を並べる
        var content = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.Minsize, INSET);
        content.AddThemeConstantOverride("separation", 0);
        button.AddChild(content);
        content.AddChild(CreateLabel(slot.Name, slot.Empty ? EmptyColor : Colors.White, NameSize));
        content.AddChild(CreateLabel(slot.Detail, slot.Empty ? EmptyColor : DetailColor, DetailSize));
        if (slot.IconPaths.Count == 0)
        {
            return button;
        }
        var icons = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        icons.AddThemeConstantOverride("separation", 8);
        content.AddChild(icons);
        foreach (string path in slot.IconPaths)
        {
            icons.AddChild(new TextureRect
            {
                Texture = GD.Load<Texture2D>(path),
                CustomMinimumSize = IconSize,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                MouseFilter = MouseFilterEnum.Ignore,
            });
        }
        return button;
    }

    private static Label CreateLabel(string text, Color color, int fontSize)
    {
        var label = new Label { Text = text, MouseFilter = MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeFontSizeOverride("font_size", fontSize);
        // 選んで明るくなった枠の上でも読めるように縁取る
        label.AddThemeColorOverride("font_outline_color", OutlineColor);
        label.AddThemeConstantOverride("outline_size", 6);
        return label;
    }
}
