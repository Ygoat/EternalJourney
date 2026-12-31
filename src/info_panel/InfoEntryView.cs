namespace EternalJourney.InfoPanel;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// 説明パネルの1項目インターフェース
/// </summary>
public interface IInfoEntryView : IVBoxContainer
{
    /// <summary>
    /// 表示内容を反映する
    /// </summary>
    /// <param name="entry">表示内容</param>
    /// <param name="compact">項目が多いときの詰めた表示（分類を見出しの横に出し、文字を小さくする）</param>
    void Apply(InfoEntry entry, bool compact);
}

/// <summary>
/// 説明パネルの1項目（見出し・タグ・本文・数値欄）。文字列はロジックが組み立てたものをそのまま出す
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class InfoEntryView : VBoxContainer, IInfoEntryView
{
    public override void _Notification(int what) => this.Notify(what);

    #region Nodes
    [Node]
    public ILabel Caption { get; set; } = default!;

    [Node]
    public TextureRect Icon { get; set; } = default!;

    [Node]
    public Label Title { get; set; } = default!;

    [Node]
    public ILabel InlineCaption { get; set; } = default!;

    [Node]
    public IControl Spacer { get; set; } = default!;

    [Node]
    public IPanelContainer Tag { get; set; } = default!;

    [Node]
    public ILabel TagLabel { get; set; } = default!;

    [Node]
    public RichTextLabel Body { get; set; } = default!;

    [Node]
    public IHFlowContainer Stats { get; set; } = default!;

    [Node]
    public PanelContainer StatTemplate { get; set; } = default!;

    /// <summary>
    /// 決まった大きさの枠に並べる数値欄
    /// </summary>
    [Node]
    public IVBoxContainer Table { get; set; } = default!;
    #endregion Nodes

    #region Exports
    /// <summary>
    /// 詰めた表示のときの見出しの文字サイズ
    /// </summary>
    [Export]
    public int CompactTitleSize { get; set; } = 30;

    /// <summary>
    /// 詰めた表示のときの本文の文字サイズ
    /// </summary>
    [Export]
    public int CompactBodySize { get; set; } = 24;

    /// <summary>
    /// 詰めた表示のときのアイコンの大きさ（px）
    /// </summary>
    [Export]
    public float CompactIconSize { get; set; } = 48f;
    #endregion Exports

    /// <summary>
    /// 決まった大きさの枠に並べるときの、段ごとの枠の幅の比（欄がこれより多ければ、最後の段をくり返す）
    /// </summary>
    private static readonly float[][] TableRows = { new[] { 180f, 156f, 247f }, new[] { 270f, 313f } };

    /// <summary>
    /// 枠の間（px）
    /// </summary>
    private const int TABLE_GAP = 8;

    /// <summary>
    /// 決まった大きさの枠に並べるときの値の文字サイズ
    /// </summary>
    private const int TABLE_VALUE_SIZE = 26;

    /// <summary>
    /// 今出している数値欄
    /// </summary>
    private readonly List<PanelContainer> _chips = new();

    /// <summary>
    /// ツリー追加前に渡された内容（OnReady で反映する）
    /// </summary>
    private (InfoEntry Entry, bool Compact)? _pending;

    public void OnReady()
    {
        if (_pending is (InfoEntry entry, bool compact))
        {
            Show(entry, compact);
        }
    }

    public void Apply(InfoEntry entry, bool compact)
    {
        if (IsNodeReady())
        {
            Show(entry, compact);
        }
        else
        {
            _pending = (entry, compact);
        }
    }

    private void Show(InfoEntry entry, bool compact)
    {
        bool hasCaption = entry.Caption.Length > 0;
        Caption.Text = entry.Caption;
        Caption.Visible = hasCaption && !compact;
        InlineCaption.Text = entry.Caption;
        InlineCaption.Visible = hasCaption && compact;
        // 詰めた表示では分類が余った幅を受け持つ（長くても見出しの行を枠より広げない）
        Spacer.Visible = !InlineCaption.Visible;
        Icon.Texture = entry.IconPath.Length > 0 ? GD.Load<Texture2D>(entry.IconPath) : null;
        Icon.Visible = Icon.Texture != null;
        // 効果の系統の色は、アイコンとタグでそろえる
        Icon.SelfModulate = EffectColors.Of(entry.Tone);
        if (compact)
        {
            Icon.CustomMinimumSize = new Vector2(CompactIconSize, CompactIconSize);
            // 共有の LabelSettings を書き換えないよう複製してから小さくする
            Title.LabelSettings = (LabelSettings)Title.LabelSettings.Duplicate();
            Title.LabelSettings.FontSize = CompactTitleSize;
            Body.AddThemeFontSizeOverride("normal_font_size", CompactBodySize);
            AddThemeConstantOverride("separation", 2);
        }
        Title.Text = entry.Title;
        Title.Visible = entry.Title.Length > 0;
        TagLabel.Text = entry.Tag;
        Tag.Visible = entry.Tag.Length > 0;
        if (entry.Tone != EffectTone.None)
        {
            Color color = EffectColors.Of(entry.Tone);
            TagLabel.AddThemeColorOverride("font_color", color);
            // 共有の枠を書き換えないよう、複製してから色を変える
            var frame = (StyleBoxFlat)Tag.GetThemeStylebox("panel").Duplicate();
            frame.BorderColor = color;
            Tag.AddThemeStyleboxOverride("panel", frame);
        }
        Body.Text = StatusText.Colorize(entry.Body);
        Body.Visible = entry.Body.Length > 0;

        foreach (PanelContainer chip in _chips)
        {
            chip.GetParent().RemoveChild(chip);
            chip.QueueFree();
        }
        _chips.Clear();
        foreach (Node row in Table.GetChildren())
        {
            Table.RemoveChild(row);
            row.QueueFree();
        }
        foreach (InfoStat stat in entry.Stats)
        {
            _chips.Add(CreateChip(stat));
        }
        bool table = entry.Layout == StatLayout.Table;
        if (table)
        {
            FillTable();
        }
        else
        {
            _chips.ForEach(chip => Stats.AddChild(chip));
        }
        Stats.Visible = !table && _chips.Count > 0;
        Table.Visible = table && _chips.Count > 0;
    }

    private PanelContainer CreateChip(InfoStat stat)
    {
        var chip = (PanelContainer)StatTemplate.Duplicate();
        chip.Visible = true;
        Label label = chip.GetNode<Label>("HBox/StatLabel");
        label.Text = stat.Label;
        if (StatusText.ColorOf(stat.Label) is Color color)
        {
            label.AddThemeColorOverride("font_color", color);
        }
        chip.GetNode<RichTextLabel>("HBox/StatValue").Text = StatusText.Colorize(stat.Value);
        return chip;
    }

    /// <summary>
    /// 数値欄を、決まった大きさの枠に並べる
    /// </summary>
    private void FillTable()
    {
        int next = 0;
        for (int i = 0; next < _chips.Count; i++)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", TABLE_GAP);
            foreach (float width in TableRows[Mathf.Min(i, TableRows.Length - 1)])
            {
                if (next == _chips.Count)
                {
                    break;
                }
                PanelContainer chip = _chips[next++];
                chip.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                chip.SizeFlagsStretchRatio = width;
                chip.GetNode<RichTextLabel>("HBox/StatValue").AddThemeFontSizeOverride("normal_font_size", TABLE_VALUE_SIZE);
                row.AddChild(chip);
            }
            Table.AddChild(row);
        }
    }

    /// <summary>
    /// 1文字あたりの表示時間（秒）
    /// </summary>
    private const float SECONDS_PER_CHAR = 0.012f;

    /// <summary>
    /// 表示の演出: 見出しが光り、アイコンと数値が弾むように出て、本文が1文字ずつ現れる
    /// </summary>
    /// <param name="delay">開始までの待ち時間（秒）</param>
    public void PlayReveal(float delay)
    {
        Tween tween = CreateTween().SetParallel();

        // 見出し: 明るく光ってから元の色に戻る
        Title.Modulate = new Color(2.2f, 2.2f, 2.2f, 1f);
        tween.TweenProperty(Title, "modulate", Colors.White, 0.4f).SetDelay(delay);

        // アイコン: 小さい状態から弾んで出る（大きさが決まってから中心を軸にする）
        Icon.Scale = Vector2.One * 0.4f;
        tween.TweenCallback(Callable.From(() => Icon.PivotOffset = Icon.Size / 2f)).SetDelay(delay);
        tween.TweenProperty(Icon, "scale", Vector2.One, 0.35f).SetDelay(delay)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);

        // 本文: 折り返しが動かないよう、組み終えた文字を順に見せる
        Body.VisibleCharactersBehavior = TextServer.VisibleCharactersBehavior.CharsAfterShaping;
        Body.VisibleRatio = 0f;
        float typeTime = Mathf.Clamp(Body.GetTotalCharacterCount() * SECONDS_PER_CHAR, 0.15f, 0.6f);
        tween.TweenProperty(Body, "visible_ratio", 1f, typeTime).SetDelay(delay + 0.08f);

        // 数値: 左から順に弾んで出る
        int index = 0;
        foreach (PanelContainer chip in _chips)
        {
            float chipDelay = delay + 0.15f + index * 0.06f;
            chip.Scale = new Vector2(0.6f, 0.6f);
            chip.Modulate = new Color(1.6f, 1.6f, 1.6f, 0f);
            tween.TweenCallback(Callable.From(() => chip.PivotOffset = chip.Size / 2f)).SetDelay(chipDelay);
            tween.TweenProperty(chip, "scale", Vector2.One, 0.3f).SetDelay(chipDelay)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            tween.TweenProperty(chip, "modulate", Colors.White, 0.3f).SetDelay(chipDelay);
            index++;
        }
    }
}
