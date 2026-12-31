namespace EternalJourney.InfoPanel;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// 起こせる掛け合わせの札を並べる欄のインターフェース
/// </summary>
public interface ISynergyTags : IHBoxContainer
{
    /// <summary>
    /// 札を並べ直す
    /// </summary>
    /// <param name="tags">札</param>
    /// <param name="hint">札の代わりに出す案内（空なら出さない）</param>
    void Show(IReadOnlyList<SynergyTag> tags, string hint = "");
}

/// <summary>
/// 起こせる掛け合わせの札を横に並べる欄（武器選択と出撃前の一覧で使う）。
/// 札には名前だけを出し、くわしい説明はマウスを乗せたときに吹き出しで出す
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

    /// <summary>
    /// 説明の吹き出し
    /// </summary>
    [Export]
    public PackedScene PopupScene { get; set; } = default!;
    #endregion Exports

    /// <summary>
    /// マウスを乗せた札の明るさ
    /// </summary>
    private static readonly Color Lit = new(1.25f, 1.25f, 1.25f);

    /// <summary>
    /// 案内の色（札より目立たせない）
    /// </summary>
    private static readonly Color HintColor = new(0.66f, 0.74f, 0.9f);

    private readonly List<Label> _tags = new();

    private InfoPopup _popup = default!;

    public void OnReady()
    {
        _popup = PopupScene.Instantiate<InfoPopup>();
        // 並びに入れず、ほかの欄の手前に出す
        _popup.TopLevel = true;
        _popup.Hide();
        AddChild(_popup);
    }

    /// <inheritdoc/>
    public void Show(IReadOnlyList<SynergyTag> tags, string hint = "")
    {
        _popup.Hide();
        foreach (Label old in _tags)
        {
            RemoveChild(old);
            old.QueueFree();
        }
        _tags.Clear();
        foreach (SynergyTag tag in tags)
        {
            Label label = TileMarks.Badge(tag.Name, EffectColors.Of(tag.Tone));
            label.AddThemeFontSizeOverride("font_size", FontSize);
            label.MouseFilter = MouseFilterEnum.Stop;
            label.MouseDefaultCursorShape = CursorShape.Help;
            // 札はこの欄と一緒に破棄されるため、購読解除は不要
            label.MouseEntered += () =>
            {
                label.Modulate = Lit;
                _popup.ShowFor(tag.Detail, label.GetGlobalRect(), PopupSide.Above);
            };
            label.MouseExited += () =>
            {
                label.Modulate = Colors.White;
                _popup.Hide();
            };
            AddChild(label);
            _tags.Add(label);
        }
        if (hint.Length > 0)
        {
            var label = new Label { Text = hint, MouseFilter = MouseFilterEnum.Ignore };
            label.AddThemeFontSizeOverride("font_size", FontSize);
            label.AddThemeColorOverride("font_color", HintColor);
            AddChild(label);
            _tags.Add(label);
        }
    }
}
