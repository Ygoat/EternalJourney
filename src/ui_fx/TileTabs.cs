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
    /// ページを送るボタンを押した（1: 次へ / -1: 前へ）
    /// </summary>
    event Action<int>? PageTurned;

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
/// タブとページで分けたタイルの一覧。選択画面で共通に使う（表示とボタンの中継のみ。どこを開くかは各画面のロジックが決める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class TileTabs : VBoxContainer, ITileTabs
{
    public override void _Notification(int what) => this.Notify(what);

    #region Signals
    public event Action<int, bool>? TileToggled;

    public event Action<int>? TabPressed;

    public event Action<int>? PageTurned;
    #endregion Signals

    #region Exports
    /// <summary>
    /// タイルの大きさ
    /// </summary>
    [Export]
    public Vector2 TileSize { get; set; } = new(182f, 190f);

    /// <summary>
    /// タイルの文字サイズ
    /// </summary>
    [Export]
    public int TileFontSize { get; set; } = 24;

    /// <summary>
    /// タイルの文字を1行に収めるか（短い名前で使う。絵を上に置いたボタンは文字の高さを2重に取るので、下端のラベルに分けて低くする）
    /// </summary>
    [Export]
    public bool SingleLine { get; set; }

    /// <summary>
    /// 絵の倍率
    /// </summary>
    [Export]
    public int IconScale { get; set; } = 2;

    /// <summary>
    /// 絵の高さ（px）。絵ごとに余白が違うときに高さをそろえる。0 なら元の絵のまま
    /// </summary>
    [Export]
    public int IconHeight { get; set; }

    /// <summary>
    /// タイルどうしの間隔（px）
    /// </summary>
    [Export]
    public int TileGap { get; set; } = 8;

    /// <summary>
    /// タブの高さ（px）
    /// </summary>
    [Export]
    public float TabHeight { get; set; } = 60f;

    /// <summary>
    /// タブの文字サイズ
    /// </summary>
    [Export]
    public int TabFontSize { get; set; } = 26;
    #endregion Exports

    /// <summary>
    /// タブを並べるノードの名前
    /// </summary>
    public const string TAB_ROW = "Tabs";

    /// <summary>
    /// タイルを並べるノードの名前
    /// </summary>
    public const string TILE_GRID = "Tiles";

    /// <summary>
    /// 1行に並べるタイルの数
    /// </summary>
    private const int COLUMNS = 3;

    /// <summary>
    /// ページを送るボタンの幅（枠の余白の上に置くので細くし、代わりに縦いっぱいに伸ばす）
    /// </summary>
    private const float TURN_WIDTH = 34f;

    /// <summary>
    /// ページの位置を示す灯の大きさ
    /// </summary>
    private const float DOT_SIZE = 12f;

    private static readonly Color DotOn = new(1f, 0.84f, 0.3f);

    private static readonly Color DotOff = new(0.25f, 0.33f, 0.55f);

    private readonly List<Button> _tabs = new();
    private readonly List<Button> _tiles = new();
    private readonly List<Button> _turns = new();
    private HBoxContainer _dots = default!;

    public void Build(TileSheet sheet)
    {
        _tabs.Clear();
        _tiles.Clear();
        _turns.Clear();
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        var row = new HBoxContainer { Name = TAB_ROW };
        row.AddThemeConstantOverride("separation", TileGap);
        AddChild(Inset(row));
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

        var page = new HBoxContainer();
        page.AddThemeConstantOverride("separation", TileGap);
        AddChild(page);
        page.AddChild(NewTurn("PrevPage", "res://assets/icons/ui/prev.tres", -1));
        // タイルの少ないページでも枠の大きさが変わらないよう、2段分の高さを取っておく
        int rows = TileSheet.PER_PAGE / COLUMNS;
        var grid = new GridContainer
        {
            Name = TILE_GRID,
            Columns = COLUMNS,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0f, (TileSize.Y * rows) + (TileGap * (rows - 1))),
        };
        grid.AddThemeConstantOverride("h_separation", TileGap);
        grid.AddThemeConstantOverride("v_separation", TileGap);
        page.AddChild(grid);
        page.AddChild(NewTurn("NextPage", "res://assets/icons/ui/next.tres", 1));

        _dots = new HBoxContainer { Alignment = AlignmentMode.Center, CustomMinimumSize = new Vector2(0f, DOT_SIZE) };
        _dots.AddThemeConstantOverride("separation", 12);
        AddChild(_dots);

        for (int i = 0; i < sheet.Tiles.Count; i++)
        {
            int index = i;
            TileView view = sheet.Tiles[i];
            Button tile = NewTile("BayButton", SingleLine ? string.Empty : view.Name, TileSize, TileFontSize);
            tile.Icon = PixelIcons.Load(view.IconPath, IconScale, IconHeight);
            tile.IconAlignment = HorizontalAlignment.Center;
            tile.VerticalIconAlignment = VerticalAlignment.Top;
            tile.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            tile.Toggled += pressed => TileToggled?.Invoke(index, pressed);
            grid.AddChild(tile);
            if (SingleLine)
            {
                TileName.Add(tile, view.Name, TileFontSize, view.Locked);
            }
            EffectColors.Tint(tile, view.Tone);
            TileLock.Apply(tile, view.Locked);
            _tiles.Add(tile);
        }
    }

    /// <summary>
    /// 枠の左右の余白を空ける（ページを送るボタンだけが余白の上に載る）
    /// </summary>
    private static MarginContainer Inset(Control content)
    {
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", TAB_INSET);
        margin.AddThemeConstantOverride("margin_right", TAB_INSET);
        margin.AddChild(content);
        return margin;
    }

    private const int TAB_INSET = 26;

    /// <summary>
    /// ページを送るボタン（タイルと同じ高さまで伸ばし、押しやすくする）
    /// </summary>
    private Button NewTurn(string name, string iconPath, int step)
    {
        var button = new Button
        {
            Name = name,
            CustomMinimumSize = new Vector2(TURN_WIDTH, 0f),
            ClipContents = true,
        };
        button.Pressed += () => PageTurned?.Invoke(step);
        // ボタンの内側の余白で幅が広がらないよう、絵は子として中央に置く
        var icon = new TextureRect
        {
            Texture = GD.Load<Texture2D>(iconPath),
            MouseFilter = MouseFilterEnum.Ignore,
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
        };
        button.AddChild(icon);
        icon.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _turns.Add(button);
        return button;
    }

    /// <summary>
    /// ページの数だけ灯を並べ、いまのページを光らせる。1ページしかなければ送るボタンも押せなくする
    /// </summary>
    private void ShowPage(int current, int pages)
    {
        foreach (Node dot in _dots.GetChildren())
        {
            _dots.RemoveChild(dot);
            dot.QueueFree();
        }
        for (int i = 0; i < pages && pages > 1; i++)
        {
            _dots.AddChild(new ColorRect
            {
                Color = i == current ? DotOn : DotOff,
                CustomMinimumSize = new Vector2(DOT_SIZE * 2f, DOT_SIZE),
                MouseFilter = MouseFilterEnum.Ignore,
            });
        }
        foreach (Button turn in _turns)
        {
            turn.Disabled = pages <= 1;
            // 場所は残したまま見えなくする（タイルの幅を変えない）
            turn.SelfModulate = turn.Disabled ? Colors.Transparent : Colors.White;
            turn.GetChild<Control>(0).Visible = !turn.Disabled;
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
        ShowPage(view.Page, view.Pages);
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
