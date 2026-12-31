namespace EternalJourney.UiFx;

using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>
    /// タイルごとの、絵の中央に重ねる札を付け替える（<see cref="TileTabs.TagCenter"/> を決めた画面だけで使う）
    /// </summary>
    void SetTags(IReadOnlyList<IReadOnlyList<string>> tags);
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
    /// 絵の倍率（0.5 刻み）
    /// </summary>
    [Export]
    public float IconScale { get; set; } = 2f;

    /// <summary>
    /// 絵の高さ（px）。絵ごとに余白が違うときに高さをそろえる。0 なら元の絵のまま
    /// </summary>
    [Export]
    public int IconHeight { get; set; }

    /// <summary>
    /// 絵に札を重ねるとき、タイルの上端から札の中心までの高さ（px）。0 なら札を出さない
    /// </summary>
    [Export]
    public float TagCenter { get; set; }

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
    /// ページを送るボタンの高さ（タイルの下に、左右いっぱいに広げて置く）
    /// </summary>
    private const float TURN_HEIGHT = 60f;

    /// <summary>
    /// 左右のボタンの間に空ける、灯を並べる幅
    /// </summary>
    private const float DOTS_WIDTH = 120f;

    /// <summary>
    /// ページの位置を示す灯の大きさ
    /// </summary>
    private const float DOT_SIZE = 12f;

    /// <summary>
    /// 絵に重ねる札どうしの間（px）と文字の大きさ、1行に並べる数
    /// </summary>
    private const int TAG_GAP = 4;

    private const int TAG_FONT_SIZE = 20;

    private const int TAGS_PER_ROW = 2;

    /// <summary>
    /// 左上の小さなアイコンの大きさと、タイルの角との間（px）
    /// </summary>
    private const float BADGE_SIZE = 32f;

    private const int BADGE_MARGIN = 10;

    /// <summary>
    /// 絵に重ねる札の色
    /// </summary>
    private static readonly Color TagColor = new(0.5f, 1f, 0.62f);

    private static readonly Color DotOn = new(1f, 0.84f, 0.3f);

    private static readonly Color DotOff = new(0.25f, 0.33f, 0.55f);

    private readonly List<Button> _tabs = new();
    private readonly List<Button> _tiles = new();
    private readonly List<Button> _turns = new();
    private readonly List<VBoxContainer> _tags = new();
    private HBoxContainer _dots = default!;

    public void Build(TileSheet sheet)
    {
        _tabs.Clear();
        _tiles.Clear();
        _turns.Clear();
        _tags.Clear();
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

        // タイルの少ないページでも枠の大きさが変わらないよう、2段分の高さを取っておく
        int rows = TileSheet.PER_PAGE / COLUMNS;
        var grid = new GridContainer
        {
            Name = TILE_GRID,
            Columns = COLUMNS,
            CustomMinimumSize = new Vector2(0f, (TileSize.Y * rows) + (TileGap * (rows - 1))),
        };
        grid.AddThemeConstantOverride("h_separation", TileGap);
        grid.AddThemeConstantOverride("v_separation", TileGap);
        AddChild(grid);

        // どのタブも1ページに収まる画面では、送るボタンの場所を取らない
        var pager = new HBoxContainer { Visible = Enumerable.Range(0, sheet.Tabs.Count).Any(tab => sheet.PagesOf(tab) > 1) };
        pager.AddThemeConstantOverride("separation", TileGap);
        AddChild(pager);
        pager.AddChild(NewTurn("PrevPage", "res://assets/icons/ui/prev.tres", -1));
        _dots = new HBoxContainer { Alignment = AlignmentMode.Center, CustomMinimumSize = new Vector2(DOTS_WIDTH, 0f) };
        _dots.AddThemeConstantOverride("separation", 12);
        pager.AddChild(_dots);
        pager.AddChild(NewTurn("NextPage", "res://assets/icons/ui/next.tres", 1));

        // 左上に小さなアイコンを出す一覧では、鍵を右上へよける
        bool badged = sheet.Tiles.Any(view => view.BadgePath.Length > 0);
        for (int i = 0; i < sheet.Tiles.Count; i++)
        {
            int index = i;
            TileView view = sheet.Tiles[i];
            Button tile = NewTile("BayButton", SingleLine ? string.Empty : view.Name, TileSize, TileFontSize);
            tile.SizeFlagsHorizontal = SizeFlags.ExpandFill;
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
            if (TagCenter > 0f)
            {
                _tags.Add(AddTagStack(tile));
            }
            if (view.BadgePath.Length > 0)
            {
                AddBadge(tile, view.BadgePath);
            }
            EffectColors.Tint(tile, view.Tone);
            TileLock.Apply(tile, view.Locked, right: badged);
            _tiles.Add(tile);
        }
    }

    /// <summary>
    /// 絵の中央に札を重ねる場所を作る（札の数が変わっても、中心の位置は動かない）
    /// </summary>
    private VBoxContainer AddTagStack(Button tile)
    {
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        tile.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide);
        center.OffsetBottom = TagCenter * 2f;
        var stack = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        stack.AddThemeConstantOverride("separation", TAG_GAP);
        center.AddChild(stack);
        return stack;
    }

    /// <summary>
    /// 左上に小さなアイコンを添える
    /// </summary>
    private static void AddBadge(Button tile, string iconPath)
    {
        var badge = new TextureRect
        {
            Texture = GD.Load<Texture2D>(iconPath),
            CustomMinimumSize = new Vector2(BADGE_SIZE, BADGE_SIZE),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        tile.AddChild(badge);
        badge.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft, LayoutPresetMode.Minsize, BADGE_MARGIN);
    }

    /// <summary>
    /// ページを送るボタン（横に長く取り、押しやすくする）
    /// </summary>
    private Button NewTurn(string name, string iconPath, int step)
    {
        var button = new Button
        {
            Name = name,
            CustomMinimumSize = new Vector2(0f, TURN_HEIGHT),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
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
                SizeFlagsVertical = SizeFlags.ShrinkCenter,
                MouseFilter = MouseFilterEnum.Ignore,
            });
        }
        foreach (Button turn in _turns)
        {
            turn.Disabled = pages <= 1;
            // 場所は残したまま見えなくする（枠の高さを変えない）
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

    public void SetTags(IReadOnlyList<IReadOnlyList<string>> tags)
    {
        for (int i = 0; i < _tags.Count; i++)
        {
            foreach (Node old in _tags[i].GetChildren())
            {
                _tags[i].RemoveChild(old);
                old.QueueFree();
            }
            foreach (string[] names in tags[i].Chunk(TAGS_PER_ROW))
            {
                var row = new HBoxContainer { Alignment = AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
                row.AddThemeConstantOverride("separation", TAG_GAP);
                foreach (string name in names)
                {
                    Label tag = TileMarks.Badge(name, TagColor);
                    tag.AddThemeFontSizeOverride("font_size", TAG_FONT_SIZE);
                    row.AddChild(tag);
                }
                _tags[i].AddChild(row);
            }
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
