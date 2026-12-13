namespace EternalJourney.InfoPanel;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Ui;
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
    public IPanelContainer Tag { get; set; } = default!;

    [Node]
    public ILabel TagLabel { get; set; } = default!;

    [Node]
    public Label Body { get; set; } = default!;

    [Node]
    public IHBoxContainer Stats { get; set; } = default!;

    [Node]
    public PanelContainer StatTemplate { get; set; } = default!;
    #endregion Nodes

    #region Exports
    /// <summary>
    /// 詰めた表示のときの見出しの文字サイズ
    /// </summary>
    [Export]
    public int CompactTitleSize { get; set; } = 26;

    /// <summary>
    /// 詰めた表示のときの本文の文字サイズ
    /// </summary>
    [Export]
    public int CompactBodySize { get; set; } = 19;

    /// <summary>
    /// 詰めた表示のときのアイコンの大きさ（px）
    /// </summary>
    [Export]
    public float CompactIconSize { get; set; } = 40f;
    #endregion Exports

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
        Icon.Texture = entry.IconPath.Length > 0 ? GD.Load<Texture2D>(entry.IconPath) : null;
        Icon.Visible = Icon.Texture != null;
        if (compact)
        {
            Icon.CustomMinimumSize = new Vector2(CompactIconSize, CompactIconSize);
            // 共有の LabelSettings を書き換えないよう複製してから小さくする
            Title.LabelSettings = (LabelSettings)Title.LabelSettings.Duplicate();
            Title.LabelSettings.FontSize = CompactTitleSize;
            Body.AddThemeFontSizeOverride("font_size", CompactBodySize);
            AddThemeConstantOverride("separation", 2);
        }
        Title.Text = entry.Title;
        Title.Visible = entry.Title.Length > 0;
        TagLabel.Text = entry.Tag;
        Tag.Visible = entry.Tag.Length > 0;
        Body.Text = entry.Body;
        Body.Visible = entry.Body.Length > 0;

        foreach (Node child in Stats.GetChildren())
        {
            if (child != StatTemplate)
            {
                Stats.RemoveChild(child);
                child.QueueFree();
            }
        }
        foreach (InfoStat stat in entry.Stats)
        {
            var chip = (PanelContainer)StatTemplate.Duplicate();
            chip.Visible = true;
            chip.GetNode<Label>("HBox/StatLabel").Text = stat.Label;
            chip.GetNode<Label>("HBox/StatValue").Text = stat.Value;
            Stats.AddChild(chip);
        }
        Stats.Visible = entry.Stats.Count > 0;
    }
}
