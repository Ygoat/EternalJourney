namespace EternalJourney.UiFx;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Ui;
using Godot;

/// <summary>
/// 起こせる掛け合わせの札を並べる欄のインターフェース
/// </summary>
public interface ISynergyTags : IHBoxContainer
{
    /// <summary>
    /// 札を並べ直す
    /// </summary>
    void Show(IReadOnlyList<TileMark> tags);
}

/// <summary>
/// 起こせる掛け合わせの札を横に並べる欄（武器選択と出撃前の一覧で使う）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SynergyTags : HBoxContainer, ISynergyTags
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 文字サイズ
    /// </summary>
    [Export]
    public int FontSize { get; set; } = 18;
    #endregion Exports

    /// <summary>
    /// 印のない札（案内の文）の色
    /// </summary>
    private static readonly Color GuideColor = new(0.55f, 0.65f, 0.82f);

    public void Show(IReadOnlyList<TileMark> tags)
    {
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }
        foreach (TileMark tag in tags)
        {
            Label label;
            if (tag.Stands)
            {
                label = TileMarks.Badge(tag.Text, EffectColors.Of(tag.Tone));
            }
            else
            {
                label = new Label { Text = tag.Text };
                label.AddThemeColorOverride("font_color", GuideColor);
            }
            label.AddThemeFontSizeOverride("font_size", FontSize);
            AddChild(label);
        }
    }
}
