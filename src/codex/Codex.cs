namespace EternalJourney.Codex;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Codex.State;
using EternalJourney.InfoPanel;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// 図鑑インターフェース
/// </summary>
public interface ICodex : IControl
{
}

/// <summary>
/// 図鑑と実績の画面（表示とボタンの中継のみ。載っているか・達成したかは CodexLogic と IProgressRepo が決める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Codex : Control, ICodex
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ICodexLogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 実績の1行のシーン
    /// </summary>
    [Export]
    public PackedScene RowScene { get; set; } = default!;

    /// <summary>
    /// 項目のタイルの大きさ
    /// </summary>
    [Export]
    public Vector2 TileSize { get; set; } = new(202f, 170f);

    /// <summary>
    /// 絵の大きい項目のタイルの大きさ
    /// </summary>
    [Export]
    public Vector2 LargeTileSize { get; set; } = new(308f, 232f);

    /// <summary>
    /// 説明の枠の高さ（px）
    /// </summary>
    [Export]
    public float InfoHeight { get; set; } = 290f;

    /// <summary>
    /// 戦歴の説明の枠の高さ（px。結果・構成・内訳が一度に見えるように高くする）
    /// </summary>
    [Export]
    public float HistoryInfoHeight { get; set; } = 600f;

    /// <summary>
    /// 項目のタイルの文字サイズ
    /// </summary>
    [Export]
    public int TileFontSize { get; set; } = 26;

    /// <summary>
    /// 絵の高さ（余白の違う絵の高さをそろえる）
    /// </summary>
    [Export]
    public int TileIconHeight { get; set; } = 92;

    /// <summary>
    /// まだ載っていないものの影の色
    /// </summary>
    [Export]
    public Color ShadowColor { get; set; } = new(0.02f, 0.03f, 0.06f);

    /// <summary>
    /// 報酬を受け取ったときにコアの数が光る色
    /// </summary>
    [Export]
    public Color ClaimFlash { get; set; } = new(1.8f, 1.8f, 1.8f);
    #endregion Exports

    #region Nodes
    [Node]
    public ILabel CoresLabel { get; set; } = default!;

    [Node]
    public ILabel CountLabel { get; set; } = default!;

    [Node]
    public IButton AchievementTab { get; set; } = default!;

    [Node]
    public IButton EnemyTab { get; set; } = default!;

    [Node]
    public IButton BossTab { get; set; } = default!;

    [Node]
    public IButton WeaponTab { get; set; } = default!;

    [Node]
    public IButton CardTab { get; set; } = default!;

    [Node]
    public IButton HistoryTab { get; set; } = default!;

    [Node]
    public IScrollContainer Scroll { get; set; } = default!;

    /// <summary>
    /// 実績を並べる所
    /// </summary>
    [Node]
    public IVBoxContainer RowList { get; set; } = default!;

    /// <summary>
    /// 図鑑の項目を並べる所
    /// </summary>
    [Node]
    public IGridContainer ItemList { get; set; } = default!;

    /// <summary>
    /// 戦歴を並べる所
    /// </summary>
    [Node]
    public IBattleHistoryList HistoryList { get; set; } = default!;

    [Node]
    public IInfoPanel InfoPanel { get; set; } = default!;

    [Node]
    public IButton ClaimButton { get; set; } = default!;

    [Node]
    public IButton BackButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));

    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());
    #endregion Dependencies

    /// <summary>
    /// 影にするときに替える色の名前（ボタンの状態ごと）
    /// </summary>
    private static readonly string[] IconColors =
    {
        "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color", "icon_focus_color",
    };

    private readonly List<AchievementRow> _rows = new();

    private readonly List<Button> _tiles = new();

    private Tween? _tween;

    /// <summary>
    /// タブのボタン（CodexTab の順）
    /// </summary>
    private IButton[] Tabs => new[] { AchievementTab, EnemyTab, BossTab, WeaponTab, CardTab, HistoryTab };

    private Action[] _tabHandlers = Array.Empty<Action>();

    public void Setup()
    {
        Logic = new CodexLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(AppRepo);
        Logic.Set(ProgressRepo);
        Logic.Set(SaveRepo);
        Binding
            .OnOutput((in CodexLogic.Output.VisibilityChanged output) => Visible = output.Visible)
            .OnOutput((in CodexLogic.Output.CoresChanged output) => CoresLabel.Text = output.Text)
            .OnOutput((in CodexLogic.Output.AchievementsChanged output) =>
            {
                SwitchTo(CodexTab.Achievement, output.Count);
                ShowRows(output.Rows);
                ClaimButton.Text = output.ClaimText;
                ClaimButton.Disabled = !output.CanClaim;
            })
            .OnOutput((in CodexLogic.Output.EntriesChanged output) =>
            {
                SwitchTo(output.Tab, output.Count);
                ShowTiles(output.Items, output.Large);
            })
            .OnOutput((in CodexLogic.Output.HistoryChanged output) =>
            {
                SwitchTo(CodexTab.History, output.Count);
                HistoryList.ShowRows(output.Rows);
            })
            .OnOutput((in CodexLogic.Output.SelectionChanged output) =>
            {
                HistoryList.Select(output.Selected);
                for (int i = 0; i < _tiles.Count; i++)
                {
                    _tiles[i].SetPressedNoSignal(i == output.Selected);
                }
                InfoPanel.SetEntries(output.Infos);
            })
            .OnOutput((in CodexLogic.Output.Claimed _) => PlayClaimed());

        IButton[] tabs = Tabs;
        _tabHandlers = new Action[tabs.Length];
        for (int i = 0; i < tabs.Length; i++)
        {
            var tab = (CodexTab)i;
            _tabHandlers[i] = () => Logic.Input(new CodexLogic.Input.TabPressed(tab));
            tabs[i].Pressed += _tabHandlers[i];
        }
        HistoryList.RowPressed += OnHistoryPressed;
        ClaimButton.Pressed += OnClaimPressed;
        BackButton.Pressed += OnBackPressed;
        Logic.Start<CodexState.Closed>();
    }

    /// <summary>
    /// 選ばれたタブに合わせて、実績・図鑑・戦歴の一覧を入れ替える
    /// </summary>
    private void SwitchTo(CodexTab tab, string count)
    {
        IButton[] tabs = Tabs;
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].SetPressedNoSignal(i == (int)tab);
        }
        bool achievements = tab == CodexTab.Achievement;
        RowList.Visible = achievements;
        ClaimButton.Visible = achievements;
        HistoryList.Visible = tab == CodexTab.History;
        ItemList.Visible = !achievements && tab != CodexTab.History;
        InfoPanel.Visible = !achievements;
        InfoPanel.CustomMinimumSize = new Vector2(0f, tab == CodexTab.History ? HistoryInfoHeight : InfoHeight);
        CountLabel.Text = count;
        Scroll.ScrollVertical = 0;
    }

    private void ShowRows(IReadOnlyList<CodexLogic.AchievementRowView> rows)
    {
        // 行は一度作ったら使い回す（実績の数は変わらない）
        while (_rows.Count < rows.Count)
        {
            AchievementRow row = RowScene.Instantiate<AchievementRow>();
            RowList.AddChild(row);
            _rows.Add(row);
        }
        for (int i = 0; i < rows.Count; i++)
        {
            _rows[i].Apply(rows[i]);
        }
    }

    private void ShowTiles(IReadOnlyList<CodexLogic.EntryView> items, bool large)
    {
        foreach (Button tile in _tiles)
        {
            ItemList.RemoveChild(tile);
            tile.QueueFree();
        }
        _tiles.Clear();
        ItemList.Columns = large ? 2 : 3;
        for (int i = 0; i < items.Count; i++)
        {
            Button tile = CreateTile(i, items[i], large);
            ItemList.AddChild(tile);
            _tiles.Add(tile);
        }
    }

    private Button CreateTile(int index, CodexLogic.EntryView item, bool large)
    {
        var button = new Button
        {
            Text = item.Label,
            Icon = PixelIcons.Load(item.IconPath, large ? 1 : 2, large ? 0 : TileIconHeight),
            ToggleMode = true,
            CustomMinimumSize = large ? LargeTileSize : TileSize,
            ThemeTypeVariation = "TileButton",
            IconAlignment = HorizontalAlignment.Center,
            VerticalIconAlignment = VerticalAlignment.Top,
            ClipText = true,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            // なぞったときに一覧を送れるようにする
            MouseFilter = MouseFilterEnum.Pass,
        };
        button.AddThemeFontSizeOverride("font_size", TileFontSize);
        if (!item.Known)
        {
            foreach (string color in IconColors)
            {
                button.AddThemeColorOverride(color, ShadowColor);
            }
        }
        // ボタンはこのノードと一緒に破棄されるため、購読解除は不要
        button.Pressed += () => Logic.Input(new CodexLogic.Input.ItemPressed(index));
        return button;
    }

    /// <summary>
    /// 受け取った手ごたえ（コアの数を一瞬光らせる）
    /// </summary>
    private void PlayClaimed()
    {
        _tween?.Kill();
        CoresLabel.Modulate = ClaimFlash;
        _tween = CreateTween();
        _tween.TweenMethod(Callable.From<Color>(color => CoresLabel.Modulate = color), ClaimFlash, Colors.White, 0.4f);
    }

    private void OnHistoryPressed(int index) => Logic.Input(new CodexLogic.Input.ItemPressed(index));

    private void OnClaimPressed() => Logic.Input(new CodexLogic.Input.ClaimPressed());

    private void OnBackPressed() => Logic.Input(new CodexLogic.Input.ClosePressed());

    public void OnExitTree()
    {
        IButton[] tabs = Tabs;
        for (int i = 0; i < tabs.Length && i < _tabHandlers.Length; i++)
        {
            tabs[i].Pressed -= _tabHandlers[i];
        }
        HistoryList.RowPressed -= OnHistoryPressed;
        ClaimButton.Pressed -= OnClaimPressed;
        BackButton.Pressed -= OnBackPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
