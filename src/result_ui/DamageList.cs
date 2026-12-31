namespace EternalJourney.ResultUI;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.ResultUI.State;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// 与ダメージの内訳のインターフェース
/// </summary>
public interface IDamageList : IVBoxContainer
{
    /// <summary>
    /// 行を並べ直す
    /// </summary>
    void SetRows(IReadOnlyList<ResultUILogic.DamageRow> rows);
}

/// <summary>
/// 与ダメージの内訳（絵・名前・棒・割合を1行ずつ並べる。一番働いた武器は金色にする）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class DamageList : VBoxContainer, IDamageList
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 1行の高さ（px）
    /// </summary>
    [Export]
    public float RowHeight { get; set; } = 36f;

    /// <summary>
    /// 名前の幅（px）
    /// </summary>
    [Export]
    public float NameWidth { get; set; } = 200f;

    /// <summary>
    /// 棒の太さ（px）
    /// </summary>
    [Export]
    public float BarHeight { get; set; } = 14f;

    /// <summary>
    /// 文字サイズ
    /// </summary>
    [Export]
    public int FontSize { get; set; } = 26;
    #endregion Exports

    private static readonly Color BestColor = new(1f, 0.84f, 0.3f);

    private static readonly Color BarColor = new(0.3f, 0.7f, 1f);

    private static readonly Color TrackColor = new(0.1f, 0.14f, 0.28f);

    public void SetRows(IReadOnlyList<ResultUILogic.DamageRow> rows)
    {
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }
        foreach (ResultUILogic.DamageRow row in rows)
        {
            AddChild(CreateRow(row));
        }
    }

    private HBoxContainer CreateRow(ResultUILogic.DamageRow row)
    {
        var line = new HBoxContainer { CustomMinimumSize = new Vector2(0f, RowHeight) };
        line.AddThemeConstantOverride("separation", 10);
        line.AddChild(new TextureRect
        {
            Texture = row.IconPath.Length > 0 ? GD.Load<Texture2D>(row.IconPath) : null,
            CustomMinimumSize = new Vector2(RowHeight, RowHeight),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        });
        line.AddChild(CreateLabel(row.Name, NameWidth, HorizontalAlignment.Left, row.Best));

        var track = new ColorRect
        {
            Color = TrackColor,
            CustomMinimumSize = new Vector2(0f, BarHeight),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        track.AddChild(new ColorRect
        {
            Color = row.Best ? BestColor : BarColor,
            AnchorRight = row.Ratio,
            AnchorBottom = 1f,
        });
        line.AddChild(track);
        line.AddChild(CreateLabel(row.Share, 66f, HorizontalAlignment.Right, row.Best));
        return line;
    }

    private Label CreateLabel(string text, float width, HorizontalAlignment alignment, bool best)
    {
        var label = new Label
        {
            Text = text,
            CustomMinimumSize = new Vector2(width, 0f),
            HorizontalAlignment = alignment,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        label.AddThemeFontSizeOverride("font_size", FontSize);
        // 状態異常の名前は、その状態異常の色にする
        if ((StatusText.ColorOf(text) ?? (best ? BestColor : (Color?)null)) is Color color)
        {
            label.AddThemeColorOverride("font_color", color);
        }
        return label;
    }
}
