namespace EternalJourney.UiFx;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Ui;
using Godot;

/// <summary>
/// タブ付きのタイル一覧インターフェース
/// </summary>
public interface ITileTabs : IVBoxContainer
{
    /// <summary>
    /// タイルを押した（番号と、押したあとの状態）
    /// </summary>
    event Action<int, bool>? TileToggled;

    /// <summary>
    /// タブを押した
    /// </summary>
    event Action<int>? TabPressed;

    /// <summary>
    /// タブとタイルを作り直す
    /// </summary>
    void Build(TileSheet sheet);

    /// <summary>
    /// タブの表示を切り替える
    /// </summary>
    void ShowTab(TabView view);

    /// <summary>
    /// タイルごとの押下状態を表示する
    /// </summary>
    void SetSelected(IReadOnlyList<bool> selected);

    /// <summary>
    /// タイルごとの印（相性）を付け替える
    /// </summary>
    void SetMarks(IReadOnlyList<TileMark> marks);
}

/// <summary>
/// タブ付きのタイル一覧。武器・スキル・SPスキルの選択画面で使う（表示とボタンの中継のみ）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class TileTabs : VBoxContainer, ITileTabs
{
    public override void _Notification(int what) => this.Notify(what);

    #region Signals
    public event Action<int, bool>? TileToggled;

    public event Action<int>? TabPressed;
    #endregion Signals

    #region Exports
    /// <summary>
    /// 1行に並べるタイルの数
    /// </summary>
    [Export]
    public int Columns { get; set; } = 5;

    /// <summary>
    /// タイルの大きさ
    /// </summary>
    [Export]
    public Vector2 TileSize { get; set; } = new(120f, 136f);

    /// <summary>
    /// タイルの文字サイズ
    /// </summary>
    [Export]
    public int TileFontSize { get; set; } = 18;

    /// <summary>
    /// タイルの文字を途中で折り返すか（単語の間がない日本語の名前で使う）
    /// </summary>
    [Export]
    public bool WrapAnywhere { get; set; }

    /// <summary>
    /// タイルどうしの間隔（px）
    /// </summary>
    [Export]
    public int TileGap { get; set; } = 10;

    /// <summary>
    /// タブの高さ（px）
    /// </summary>
    [Export]
    public float TabHeight { get; set; } = 52f;

    /// <summary>
    /// タブの文字サイズ
    /// </summary>
    [Export]
    public int TabFontSize { get; set; } = 24;
    #endregion Exports

    /// <summary>
    /// タブを並べるノードの名前
    /// </summary>
    public const string TAB_ROW = "Tabs";

    /// <summary>
    /// タイルを並べるノードの名前
    /// </summary>
    public const string TILE_GRID = "Tiles";

    private readonly List<Button> _tabs = new();
    private readonly List<Button> _tiles = new();

    public void Build(TileSheet sheet)
    {
        _tabs.Clear();
        _tiles.Clear();
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        var row = new HBoxContainer { Name = TAB_ROW };
        row.AddThemeConstantOverride("separation", TileGap);
        AddChild(row);
        for (int i = 0; i < sheet.Tabs.Count; i++)
        {
            int index = i;
            Button tab = NewTile("BayTab", sheet.Tabs[i], new Vector2(0f, TabHeight), TabFontSize);
            tab.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            // ボタンはこのノードと一緒に破棄されるため、購読解除は不要
            tab.Pressed += () => TabPressed?.Invoke(index);
            row.AddChild(tab);
            _tabs.Add(tab);
        }

        var grid = new GridContainer { Name = TILE_GRID, Columns = Columns, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        grid.AddThemeConstantOverride("h_separation", TileGap);
        grid.AddThemeConstantOverride("v_separation", TileGap);
        AddChild(grid);
        for (int i = 0; i < sheet.Tiles.Count; i++)
        {
            int index = i;
            TileView view = sheet.Tiles[i];
            Button tile = NewTile("BayButton", view.Name, TileSize, TileFontSize);
            tile.Icon = GD.Load<Texture2D>(view.IconPath);
            tile.IconAlignment = HorizontalAlignment.Center;
            tile.VerticalIconAlignment = VerticalAlignment.Top;
            tile.AutowrapMode = WrapAnywhere ? TextServer.AutowrapMode.Arbitrary : TextServer.AutowrapMode.WordSmart;
            tile.Toggled += pressed => TileToggled?.Invoke(index, pressed);
            grid.AddChild(tile);
            EffectColors.Tint(tile, view.Tone);
            TileLock.Apply(tile, view.Locked);
            _tiles.Add(tile);
        }
    }

    public void ShowTab(TabView view)
    {
        for (int i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].Text = view.Labels[i];
            _tabs[i].SetPressedNoSignal(i == view.Active);
            TileMarks.Apply(_tabs[i], new TileMark(view.Marks[i]));
        }
        for (int i = 0; i < _tiles.Count; i++)
        {
            _tiles[i].Visible = view.Visible[i];
        }
    }

    public void SetSelected(IReadOnlyList<bool> selected)
    {
        for (int i = 0; i < _tiles.Count; i++)
        {
            _tiles[i].SetPressedNoSignal(selected[i]);
        }
    }

    public void SetMarks(IReadOnlyList<TileMark> marks)
    {
        for (int i = 0; i < _tiles.Count; i++)
        {
            TileMarks.Apply(_tiles[i], marks[i]);
        }
    }

    private static Button NewTile(string style, string text, Vector2 size, int fontSize)
    {
        var button = new Button
        {
            Text = text,
            ToggleMode = true,
            CustomMinimumSize = size,
            ThemeTypeVariation = style,
        };
        button.AddThemeFontSizeOverride("font_size", fontSize);
        return button;
    }
}
