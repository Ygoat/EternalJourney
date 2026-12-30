namespace EternalJourney.Hangar;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.BuildPicker;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Hangar.State;
using EternalJourney.InfoPanel;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// 格納庫インターフェース
/// </summary>
public interface IHangar : IControl
{
}

/// <summary>
/// 格納庫画面（表示とボタンの中継のみ。値段や効果は HangarLogic と IProgressRepo が決める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Hangar : Control, IHangar
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IHangarLogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 項目のタイルの大きさ
    /// </summary>
    [Export]
    public Vector2 TileSize { get; set; } = new(186f, 178f);

    /// <summary>
    /// 項目のタイルの文字サイズ
    /// </summary>
    [Export]
    public int TileFontSize { get; set; } = 24;

    /// <summary>
    /// 項目の絵の高さ（余白の違う絵の高さをそろえる）
    /// </summary>
    [Export]
    public int TileIconHeight { get; set; } = 76;

    /// <summary>
    /// 説明の欄の高さ
    /// </summary>
    [Export]
    public float InfoHeight { get; set; } = 236f;

    /// <summary>
    /// 説明の欄の高さ（ビルドのタブ。装備を全部書くので広く取る）
    /// </summary>
    [Export]
    public float BuildInfoHeight { get; set; } = 330f;

    /// <summary>
    /// 買えたときにコアの数が光る色
    /// </summary>
    [Export]
    public Color SpendFlash { get; set; } = new(1.8f, 1.8f, 1.8f);
    #endregion Exports

    #region Nodes
    [Node]
    public ILabel CoresLabel { get; set; } = default!;

    [Node]
    public IButton ShipTab { get; set; } = default!;

    [Node]
    public IButton WeaponTab { get; set; } = default!;

    [Node]
    public IButton CrewTab { get; set; } = default!;

    [Node]
    public IButton UnlockTab { get; set; } = default!;

    [Node]
    public IButton BuildTab { get; set; } = default!;

    [Node]
    public IScrollContainer Scroll { get; set; } = default!;

    /// <summary>
    /// 船を並べる段
    /// </summary>
    [Node]
    public IHBoxContainer ShipList { get; set; } = default!;

    /// <summary>
    /// 項目を並べる所
    /// </summary>
    [Node]
    public IGridContainer ItemList { get; set; } = default!;

    /// <summary>
    /// ビルドの枠を並べる所
    /// </summary>
    [Node]
    public IBuildList BuildList { get; set; } = default!;

    [Node]
    public IInfoPanel InfoPanel { get; set; } = default!;

    [Node]
    public IButton ActionButton { get; set; } = default!;

    /// <summary>
    /// ビルドを消すボタン（ビルドのタブだけに出す）
    /// </summary>
    [Node]
    public IButton ClearButton { get; set; } = default!;

    [Node]
    public IButton BackButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());

    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    private readonly List<Button> _tiles = new();

    private HangarTab? _shownTab;

    private Tween? _tween;

    /// <summary>
    /// タブのボタン（HangarTab の順）
    /// </summary>
    private IButton[] Tabs => new[] { ShipTab, WeaponTab, CrewTab, UnlockTab, BuildTab };

    private Action[] _tabHandlers = Array.Empty<Action>();

    public void Setup()
    {
        Logic = new HangarLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(AppRepo);
        Logic.Set(SaveRepo);
        Logic.Set(ProgressRepo);
        Binding
            .OnOutput((in HangarLogic.Output.VisibilityChanged output) => Visible = output.Visible)
            .OnOutput((in HangarLogic.Output.CoresChanged output) => CoresLabel.Text = output.Text)
            .OnOutput((in HangarLogic.Output.ItemsChanged output) => ShowItems(output.Tab, output.Items))
            .OnOutput((in HangarLogic.Output.SelectionChanged output) =>
            {
                for (int i = 0; i < _tiles.Count; i++)
                {
                    _tiles[i].SetPressedNoSignal(i == output.Selected);
                }
                BuildList.Select(output.Selected);
                InfoPanel.SetEntries(new[] { output.Info });
                ActionButton.Text = output.ActionText;
                ActionButton.Disabled = !output.CanAct;
            })
            .OnOutput((in HangarLogic.Output.BuildsShown output) => ShowBuilds(output.Builds))
            .OnOutput((in HangarLogic.Output.ClearChanged output) =>
            {
                ClearButton.Text = output.Text;
                ClearButton.Visible = output.Text.Length > 0;
            })
            .OnOutput((in HangarLogic.Output.Succeeded output) => PlaySucceeded(output.Index));

        IButton[] tabs = Tabs;
        _tabHandlers = new Action[tabs.Length];
        for (int i = 0; i < tabs.Length; i++)
        {
            var tab = (HangarTab)i;
            _tabHandlers[i] = () => Logic.Input(new HangarLogic.Input.TabPressed(tab));
            tabs[i].Pressed += _tabHandlers[i];
        }
        ActionButton.Pressed += OnActionPressed;
        ClearButton.Pressed += OnClearPressed;
        BuildList.SlotPressed += OnItemPressed;
        BackButton.Pressed += OnBackPressed;
        Logic.Start<HangarState.Closed>();
    }

    /// <summary>
    /// タイルを並べる（同じタブのままなら、今あるタイルの表示だけを替える）
    /// </summary>
    private void ShowItems(HangarTab tab, IReadOnlyList<HangarLogic.ItemView> items)
    {
        SelectTab(tab);
        if (_shownTab != tab || _tiles.Count != items.Count)
        {
            RebuildTiles(items);
            _shownTab = tab;
        }
        for (int i = 0; i < items.Count; i++)
        {
            _tiles[i].Text = items[i].Label;
            _tiles[i].Icon = PixelIcons.Load(items[i].IconPath, items[i].Large ? 1 : 2, items[i].Large ? 0 : TileIconHeight);
            TileLock.Apply(_tiles[i], items[i].Locked);
        }
    }

    /// <summary>
    /// ビルドの枠を並べる（ほかのタブのタイルは片付ける）
    /// </summary>
    private void ShowBuilds(IReadOnlyList<BuildSlotView> builds)
    {
        SelectTab(HangarTab.Build);
        if (_shownTab != HangarTab.Build)
        {
            RebuildTiles(Array.Empty<HangarLogic.ItemView>());
            _shownTab = HangarTab.Build;
        }
        BuildList.ShowSlots(builds);
    }

    private void SelectTab(HangarTab tab)
    {
        IButton[] tabs = Tabs;
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].SetPressedNoSignal(i == (int)tab);
        }
        BuildList.Visible = tab == HangarTab.Build;
        ItemList.Visible = tab != HangarTab.Build;
        InfoPanel.CustomMinimumSize = new Vector2(0f, tab == HangarTab.Build ? BuildInfoHeight : InfoHeight);
    }

    private void RebuildTiles(IReadOnlyList<HangarLogic.ItemView> items)
    {
        _tween?.Kill();
        foreach (Button tile in _tiles)
        {
            tile.GetParent().RemoveChild(tile);
            tile.QueueFree();
        }
        _tiles.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            Button tile = CreateTile(i);
            if (items[i].Large)
            {
                ShipList.AddChild(tile);
            }
            else
            {
                ItemList.AddChild(tile);
            }
            _tiles.Add(tile);
        }
        ShipList.Visible = ShipList.GetChildCount() > 0;
        Scroll.ScrollVertical = 0;
    }

    private Button CreateTile(int index)
    {
        var button = new Button
        {
            ToggleMode = true,
            CustomMinimumSize = TileSize,
            ThemeTypeVariation = "BayButton",
            IconAlignment = HorizontalAlignment.Center,
            VerticalIconAlignment = VerticalAlignment.Top,
            ClipText = true,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            // なぞったときに一覧を送れるようにする
            MouseFilter = MouseFilterEnum.Pass,
        };
        button.AddThemeFontSizeOverride("font_size", TileFontSize);
        // ボタンはこのノードと一緒に破棄されるため、購読解除は不要
        button.Pressed += () => OnItemPressed(index);
        return button;
    }

    /// <summary>
    /// 買えた手ごたえ（タイルとコアの数を一瞬光らせる）
    /// </summary>
    private void PlaySucceeded(int index)
    {
        _tween?.Kill();
        foreach (Button tile in _tiles)
        {
            tile.Modulate = Colors.White;
        }
        _tiles[index].Modulate = SpendFlash;
        CoresLabel.Modulate = SpendFlash;
        _tween = CreateTween().SetParallel();
        _tween.TweenProperty(_tiles[index], "modulate", Colors.White, 0.4f);
        _tween.TweenMethod(Callable.From<Color>(color => CoresLabel.Modulate = color), SpendFlash, Colors.White, 0.4f);
    }

    private void OnItemPressed(int index) => Logic.Input(new HangarLogic.Input.ItemPressed(index));

    private void OnClearPressed() => Logic.Input(new HangarLogic.Input.ClearPressed());

    private void OnActionPressed() => Logic.Input(new HangarLogic.Input.ActionPressed());

    private void OnBackPressed() => Logic.Input(new HangarLogic.Input.ClosePressed());

    public void OnExitTree()
    {
        IButton[] tabs = Tabs;
        for (int i = 0; i < tabs.Length && i < _tabHandlers.Length; i++)
        {
            tabs[i].Pressed -= _tabHandlers[i];
        }
        ActionButton.Pressed -= OnActionPressed;
        ClearButton.Pressed -= OnClearPressed;
        BuildList.SlotPressed -= OnItemPressed;
        BackButton.Pressed -= OnBackPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
