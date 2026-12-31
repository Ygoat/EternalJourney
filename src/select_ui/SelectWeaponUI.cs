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

    #region Nodes
    /// <summary>
    /// 武器のタブとタイル
    /// </summary>
    [Node]
    public ITileTabs WeaponTabs { get; set; } = default!;

    /// <summary>
    /// 乗っている船の絵
    /// </summary>
    [Node]
    public ITextureRect ShipImage { get; set; } = default!;

    [Node]
    public IButton Slot0 { get; set; } = default!;

    [Node]
    public IButton Slot1 { get; set; } = default!;

    [Node]
    public IButton Slot2 { get; set; } = default!;

    [Node]
    public IButton Slot3 { get; set; } = default!;

    // 銃座の武器が与える状態異常のアイコン
    [Node]
    public ITextureRect SlotStatus0 { get; set; } = default!;

    [Node]
    public ITextureRect SlotStatus1 { get; set; } = default!;

    [Node]
    public ITextureRect SlotStatus2 { get; set; } = default!;

    [Node]
    public ITextureRect SlotStatus3 { get; set; } = default!;

    /// <summary>
    /// 起こせる掛け合わせの札
    /// </summary>
    [Node]
    public ISynergyTags SynergyTags { get; set; } = default!;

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

    /// <summary>
    /// 進み具合リポジトリ
    /// </summary>
    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    /// <summary>
    /// 銃座ボタンごとの押下ハンドラ（解除用に保持する）
    /// </summary>
    private Action[] _slotHandlers = Array.Empty<Action>();

    /// <summary>
    /// 銃座ボタン（銃座 0〜3 の順。0: 左上 / 1: 左下 / 2: 右上 / 3: 右下）
    /// </summary>
    private IButton[] SlotButtons => new[] { Slot0, Slot1, Slot2, Slot3 };

    /// <summary>
    /// 銃座ごとの、状態異常のアイコン（銃座 0〜3 の順）
    /// </summary>
    private ITextureRect[] SlotStatuses => new[] { SlotStatus0, SlotStatus1, SlotStatus2, SlotStatus3 };

    public void Setup()
    {
        Logic = new SelectWeaponUILogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(GameRepo);
        Logic.Set(ProgressRepo);
        Logic.Set(new Random());

        Binding
            .OnOutput((in SelectWeaponUILogic.Output.Initialized output) =>
            {
                ShipImage.Texture = GD.Load<Texture2D>(output.ShipIcon);
                WeaponTabs.Build(output.Sheet);
            })
            .OnOutput((in SelectWeaponUILogic.Output.TabChanged output) => WeaponTabs.ShowTab(output.View))
            .OnOutput((in SelectWeaponUILogic.Output.SynergyChanged output) =>
            {
                WeaponTabs.SetMarks(output.Marks);
                SynergyTags.Show(output.Synergies, output.Hint);
            })
            .OnOutput((in SelectWeaponUILogic.Output.SelectionChanged output) =>
            {
                WeaponTabs.SetSelected(output.Equipped);
                WeaponTabs.SetTags(output.SlotNames);
                IButton[] slots = SlotButtons;
                ITextureRect[] statuses = SlotStatuses;
                for (int i = 0; i < slots.Length && i < output.Slots.Count; i++)
                {
                    slots[i].Text = output.Slots[i].Label;
                    slots[i].Icon = LoadIcon(output.Slots[i].IconPath);
                    statuses[i].Texture = LoadIcon(output.Slots[i].StatusPath);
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
        WeaponTabs.TabPressed += OnTabPressed;
        WeaponTabs.PageTurned += OnPageTurned;
        WeaponTabs.TileToggled += OnWeaponToggled;
        RandomButton.Pressed += OnRandomPressed;
        BackButton.Pressed += OnBackPressed;
        ConfirmButton.Pressed += OnConfirmPressed;
        Logic.Start<SelectWeaponUIState.Idle>();
    }

    /// <summary>
    /// アイコンを読む（空なら何も出さない）
    /// </summary>
    private static Texture2D LoadIcon(string path) => path.Length > 0 ? GD.Load<Texture2D>(path) : null!;

    private void OnTabPressed(int tab) => Logic.Input(new SelectWeaponUILogic.Input.TabPressed(tab));

    private void OnPageTurned(int step) => Logic.Input(new SelectWeaponUILogic.Input.PageTurned(step));

    private void OnWeaponToggled(int index, bool pressed) => Logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(index));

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
        WeaponTabs.TabPressed -= OnTabPressed;
        WeaponTabs.PageTurned -= OnPageTurned;
        WeaponTabs.TileToggled -= OnWeaponToggled;
        RandomButton.Pressed -= OnRandomPressed;
        BackButton.Pressed -= OnBackPressed;
        ConfirmButton.Pressed -= OnConfirmPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
