namespace EternalJourney.BattleUI;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.BattleUI.State;
using EternalJourney.ResearchUI;
using Godot;

/// <summary>
/// 取得した研究カードのアイコンの列のインターフェース
/// </summary>
public interface IAcquiredIcons : IVBoxContainer
{
    /// <summary>
    /// マウスが乗ったアイコンの変化（何番目か。離れたら null）
    /// </summary>
    event Action<int?>? Hovered;

    /// <summary>
    /// アイコンの範囲
    /// </summary>
    Rect2 AreaOf(int index);

    /// <summary>
    /// アイコンを並べ直し、増えたものを弾ませる
    /// </summary>
    void ShowCards(IReadOnlyList<BattleUILogic.AcquiredCardIcon> cards);
}

/// <summary>
/// 取得した研究カードを、アイコンで上から順に並べる列（収まりきらなくなったら、▲▼ボタンかホイールで送る）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class AcquiredIcons : VBoxContainer, IAcquiredIcons
{
    public override void _Notification(int what) => this.Notify(what);

    #region Signals
    /// <inheritdoc/>
    public event Action<int?>? Hovered;
    #endregion Signals

    #region Exports
    /// <summary>
    /// アイコンの枠の大きさ（px）
    /// </summary>
    [Export]
    public float IconSize { get; set; } = 56f;

    /// <summary>
    /// 枚数の文字サイズ
    /// </summary>
    [Export]
    public int FontSize { get; set; } = 24;

    /// <summary>
    /// 増えたアイコンが弾む大きさと時間（秒）
    /// </summary>
    [Export]
    public float PopScale { get; set; } = 1.9f;

    [Export]
    public float PopTime { get; set; } = 0.45f;

    /// <summary>
    /// 送るのにかける時間（秒）
    /// </summary>
    [Export]
    public float ScrollTime { get; set; } = 0.2f;
    #endregion Exports

    #region Nodes
    [Node]
    public IButton UpButton { get; set; } = default!;

    [Node]
    public IButton DownButton { get; set; } = default!;

    /// <summary>
    /// アイコンを見せる範囲
    /// </summary>
    [Node]
    public IScrollContainer Window { get; set; } = default!;

    [Node]
    public IVBoxContainer List { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 枠の太さ（px。2px が1ドット）
    /// </summary>
    private const int BORDER = 4;

    private static readonly Color BackColor = new(0.03f, 0.05f, 0.13f, 0.82f);

    private static readonly Color OutlineColor = new(0.02f, 0.03f, 0.1f);

    private readonly List<(BattleUILogic.AcquiredCardIcon Card, Panel Node)> _icons = new();

    private IconWindow _window;

    /// <summary>
    /// 送り先の、いちばん上に見せる行
    /// </summary>
    private int _top;

    private Tween? _scroll;

    public void OnReady()
    {
        _window = new IconWindow(IconSize, List.GetThemeConstant("separation"), Size.Y, UpButton.CustomMinimumSize.Y);
        UpButton.Pressed += OnUpPressed;
        DownButton.Pressed += OnDownPressed;
        Window.GetVScrollBar().ValueChanged += OnScrolled;
        Fit();
    }

    public void OnExitTree()
    {
        UpButton.Pressed -= OnUpPressed;
        DownButton.Pressed -= OnDownPressed;
    }

    /// <inheritdoc/>
    public Rect2 AreaOf(int index) => new(_icons[index].Node.GlobalPosition, _icons[index].Node.Size);

    /// <inheritdoc/>
    public void ShowCards(IReadOnlyList<BattleUILogic.AcquiredCardIcon> cards)
    {
        int? changed = null;
        for (int i = 0; i < cards.Count; i++)
        {
            bool added = i >= _icons.Count;
            if (!added && _icons[i].Card == cards[i])
            {
                continue;
            }
            changed = i;
            Panel icon = CreateIcon(cards[i], i);
            if (added)
            {
                List.AddChild(icon);
                _icons.Add((cards[i], icon));
            }
            else
            {
                Panel old = _icons[i].Node;
                // 消えるアイコンの説明を残さない
                Hovered?.Invoke(null);
                List.RemoveChild(old);
                old.QueueFree();
                List.AddChild(icon);
                List.MoveChild(icon, i);
                _icons[i] = (cards[i], icon);
            }
            Pop(icon);
        }
        while (_icons.Count > cards.Count)
        {
            _icons[^1].Node.QueueFree();
            _icons.RemoveAt(_icons.Count - 1);
        }
        Fit();
        // 増えたアイコンが見える位置まで送る
        ScrollTo(_window.TopToShow(changed ?? _top, _top, _icons.Count));
    }

    /// <summary>
    /// 見せる範囲を枚数に合わせ、収まりきらないときだけ▲▼を出す
    /// </summary>
    private void Fit()
    {
        bool overflows = _window.Overflows(_icons.Count);
        UpButton.Visible = overflows;
        DownButton.Visible = overflows;
        // 収まっている間は、弾んで大きくなったアイコンの端を切らない
        Window.ClipContents = overflows;
        Window.CustomMinimumSize = new Vector2(0f, _window.VisibleHeight(_icons.Count));
    }

    private void OnUpPressed() => ScrollTo(_top - _window.PageRows(_icons.Count));

    private void OnDownPressed() => ScrollTo(_top + _window.PageRows(_icons.Count));

    /// <summary>
    /// 指定した行がいちばん上に来るまで、滑らかに送る
    /// </summary>
    private void ScrollTo(int top)
    {
        _top = Mathf.Clamp(top, 0, _window.LastTop(_icons.Count));
        ShowEnds();
        _scroll?.Kill();
        _scroll = CreateTween();
        _scroll.TweenMethod(Callable.From<float>(value => Window.ScrollVertical = Mathf.RoundToInt(value)),
            (float)Window.ScrollVertical, _top * _window.RowHeight, ScrollTime)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    /// <summary>
    /// 送られて動いた（ホイールで送ったときは、その位置から▲▼で続けられるようにする）
    /// </summary>
    private void OnScrolled(double value)
    {
        // 動いたアイコンの説明を残さない
        Hovered?.Invoke(null);
        if (_scroll?.IsRunning() != true)
        {
            _top = Mathf.Clamp(Mathf.RoundToInt((float)value / _window.RowHeight), 0, _window.LastTop(_icons.Count));
            ShowEnds();
        }
    }

    /// <summary>
    /// 端まで来た方向のボタンは押せなくする
    /// </summary>
    private void ShowEnds()
    {
        UpButton.Disabled = _top <= 0;
        DownButton.Disabled = _top >= _window.LastTop(_icons.Count);
    }

    private Panel CreateIcon(BattleUILogic.AcquiredCardIcon card, int index)
    {
        Color color = ResearchCardStyle.RarityColor(card.Rarity);
        var panel = new Panel
        {
            CustomMinimumSize = new Vector2(IconSize, IconSize),
            PivotOffset = new Vector2(IconSize, IconSize) / 2f,
            MouseFilter = MouseFilterEnum.Pass,
        };
        // アイコンはこのノードと一緒に破棄されるため、購読解除は不要
        panel.MouseEntered += () => Hovered?.Invoke(index);
        panel.MouseExited += () => Hovered?.Invoke(null);
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = BackColor,
            BorderColor = color,
            BorderWidthLeft = BORDER,
            BorderWidthTop = BORDER,
            BorderWidthRight = BORDER,
            BorderWidthBottom = BORDER,
            AntiAliasing = false,
        });
        var image = new TextureRect
        {
            Texture = GD.Load<Texture2D>(card.IconPath),
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            MouseFilter = MouseFilterEnum.Ignore,
            // 白い絵に、枠と同じ系統の色を薄く乗せる
            SelfModulate = color.Lerp(Colors.White, 0.45f),
        };
        panel.AddChild(image);
        image.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        if (card.CountText.Length > 0)
        {
            var count = new Label
            {
                Text = card.CountText,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            count.AddThemeFontSizeOverride("font_size", FontSize);
            count.AddThemeColorOverride("font_outline_color", OutlineColor);
            count.AddThemeConstantOverride("outline_size", 10);
            panel.AddChild(count);
            count.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            count.OffsetBottom = 8f;
            count.OffsetRight = -2f;
        }
        return panel;
    }

    /// <summary>
    /// 増えたアイコンを、大きく光らせてから元の大きさへ戻す
    /// </summary>
    private void Pop(Panel icon)
    {
        icon.Scale = Vector2.One * PopScale;
        icon.Modulate = new Color(2f, 2f, 2f);
        Tween tween = icon.CreateTween().SetParallel();
        tween.TweenProperty(icon, "scale", Vector2.One, PopTime).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(icon, "modulate", Colors.White, PopTime);
    }
}
