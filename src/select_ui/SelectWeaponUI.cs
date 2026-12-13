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
/// 武器選択UIインターフェース
/// </summary>
public interface ISelectWeaponUI : IControl
{
}

/// <summary>
/// 武器選択UI（表示とボタンの中継のみ。どの銃座に何を入れるかは SelectWeaponUILogic が決める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SelectWeaponUI : Control, ISelectWeaponUI
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ISelectWeaponUILogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 武器ボタンの大きさ
    /// </summary>
    [Export]
    public Vector2 WeaponButtonSize { get; set; } = new(136f, 136f);

    /// <summary>
    /// 武器ボタンの文字サイズ
    /// </summary>
    [Export]
    public int WeaponFontSize { get; set; } = 22;

    /// <summary>
    /// 武器アイコンの最大幅（px）
    /// </summary>
    [Export]
    public int WeaponIconWidth { get; set; } = 48;
    #endregion Exports

    #region Nodes
    [Node]
    public IGridContainer WeaponList { get; set; } = default!;

    [Node]
    public IButton Slot0 { get; set; } = default!;

    [Node]
    public IButton Slot1 { get; set; } = default!;

    [Node]
    public IButton Slot2 { get; set; } = default!;

    [Node]
    public IButton Slot3 { get; set; } = default!;

    [Node]
    public IButton RandomButton { get; set; } = default!;

    [Node]
    public IButton ConfirmButton { get; set; } = default!;

    [Node]
    public IInfoPanel InfoPanel { get; set; } = default!;

    [Node]
    public IButton BackButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IGameRepo GameRepo => this.DependOn<IGameRepo>();
    #endregion Dependencies

    private readonly List<Button> _weaponButtons = new();

    /// <summary>
    /// 銃座ボタンごとの押下ハンドラ（解除用に保持する）
    /// </summary>
    private Action[] _slotHandlers = Array.Empty<Action>();

    /// <summary>
    /// 銃座ボタン（銃座 0〜3 の順。0: 左上 / 1: 左下 / 2: 右上 / 3: 右下）
    /// </summary>
    private IButton[] SlotButtons => new[] { Slot0, Slot1, Slot2, Slot3 };

    public void Setup()
    {
        Logic = new SelectWeaponUILogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(GameRepo);
        Logic.Set(new Random());

        Binding
            .OnOutput((in SelectWeaponUILogic.Output.Initialized output) => CreateWeaponButtons(output.WeaponNames, output.WeaponIcons))
            .OnOutput((in SelectWeaponUILogic.Output.SelectionChanged output) =>
            {
                for (int i = 0; i < _weaponButtons.Count && i < output.Equipped.Count; i++)
                {
                    _weaponButtons[i].SetPressedNoSignal(output.Equipped[i]);
                }
                IButton[] slots = SlotButtons;
                for (int i = 0; i < slots.Length && i < output.Slots.Count; i++)
                {
                    slots[i].Text = output.Slots[i].Label;
                    slots[i].Icon = output.Slots[i].IconPath.Length > 0 ? GD.Load<Texture2D>(output.Slots[i].IconPath) : null!;
                    slots[i].SetPressedNoSignal(i == output.ActiveSlot);
                }
                ConfirmButton.Disabled = !output.CanConfirm;
                InfoPanel.SetEntries(output.Info);
            });

        IButton[] targets = SlotButtons;
        _slotHandlers = new Action[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            int slot = i;
            targets[i].ToggleMode = true;
            _slotHandlers[i] = () => Logic.Input(new SelectWeaponUILogic.Input.SlotPressed(slot));
            targets[i].Pressed += _slotHandlers[i];
        }
        RandomButton.Pressed += OnRandomPressed;
        BackButton.Pressed += OnBackPressed;
        ConfirmButton.Pressed += OnConfirmPressed;
        Logic.Start<SelectWeaponUIState.Idle>();
    }

    /// <summary>
    /// 武器ごとのトグルボタンを並べる（押下状態はロジックの出力で決める）
    /// </summary>
    private void CreateWeaponButtons(IReadOnlyList<string> names, IReadOnlyList<string> icons)
    {
        _weaponButtons.Clear();
        foreach (Node child in WeaponList.GetChildren())
        {
            WeaponList.RemoveChild(child);
            child.QueueFree();
        }
        for (int i = 0; i < names.Count; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = names[i],
                Icon = GD.Load<Texture2D>(icons[i]),
                ToggleMode = true,
                CustomMinimumSize = WeaponButtonSize,
                IconAlignment = HorizontalAlignment.Center,
                VerticalIconAlignment = VerticalAlignment.Top,
                ExpandIcon = true,
                AutowrapMode = TextServer.AutowrapMode.Arbitrary,
            };
            button.AddThemeFontSizeOverride("font_size", WeaponFontSize);
            button.AddThemeConstantOverride("icon_max_width", WeaponIconWidth);
            // ボタンはこのノードと一緒に破棄されるため、購読解除は不要
            button.Pressed += () => Logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(index));
            WeaponList.AddChild(button);
            _weaponButtons.Add(button);
        }
    }

    private void OnRandomPressed() => Logic.Input(new SelectWeaponUILogic.Input.RandomPressed());

    private void OnBackPressed() => Logic.Input(new SelectWeaponUILogic.Input.BackPressed());

    private void OnConfirmPressed() => Logic.Input(new SelectWeaponUILogic.Input.ConfirmPressed());

    public void OnExitTree()
    {
        IButton[] targets = SlotButtons;
        for (int i = 0; i < targets.Length && i < _slotHandlers.Length; i++)
        {
            targets[i].Pressed -= _slotHandlers[i];
        }
        RandomButton.Pressed -= OnRandomPressed;
        BackButton.Pressed -= OnBackPressed;
        ConfirmButton.Pressed -= OnConfirmPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
