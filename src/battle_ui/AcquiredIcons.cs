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
public interface IAcquiredIcons : IVFlowContainer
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
/// 取得した研究カードを、アイコンで上から順に並べる列（下まで来たら右の列へ続く）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class AcquiredIcons : VFlowContainer, IAcquiredIcons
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
    #endregion Exports

    /// <summary>
    /// 枠の太さ（px。2px が1ドット）
    /// </summary>
    private const int BORDER = 4;

    private static readonly Color BackColor = new(0.03f, 0.05f, 0.13f, 0.82f);

    private static readonly Color OutlineColor = new(0.02f, 0.03f, 0.1f);

    private readonly List<(BattleUILogic.AcquiredCardIcon Card, Panel Node)> _icons = new();

    /// <inheritdoc/>
    public Rect2 AreaOf(int index) => new(_icons[index].Node.GlobalPosition, _icons[index].Node.Size);

    public void ShowCards(IReadOnlyList<BattleUILogic.AcquiredCardIcon> cards)
    {
        for (int i = 0; i < cards.Count; i++)
        {
            bool added = i >= _icons.Count;
            if (!added && _icons[i].Card == cards[i])
            {
                continue;
            }
            Panel icon = CreateIcon(cards[i], i);
            if (added)
            {
                AddChild(icon);
                _icons.Add((cards[i], icon));
            }
            else
            {
                Panel old = _icons[i].Node;
                // 消えるアイコンの説明を残さない
                Hovered?.Invoke(null);
                RemoveChild(old);
                old.QueueFree();
                AddChild(icon);
                MoveChild(icon, i);
                _icons[i] = (cards[i], icon);
            }
            Pop(icon);
        }
        while (_icons.Count > cards.Count)
        {
            _icons[^1].Node.QueueFree();
            _icons.RemoveAt(_icons.Count - 1);
        }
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
