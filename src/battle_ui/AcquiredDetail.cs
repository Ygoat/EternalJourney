namespace EternalJourney.BattleUI;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.InfoPanel;
using Godot;

/// <summary>
/// 取得した研究カードの説明の吹き出しインターフェース
/// </summary>
public interface IAcquiredDetail : IPanelContainer
{
    /// <summary>
    /// アイコンの右に説明を出す
    /// </summary>
    /// <param name="entry">説明</param>
    /// <param name="icon">アイコンの範囲</param>
    void ShowFor(InfoEntry entry, Rect2 icon);
}

/// <summary>
/// 取得した研究カードの説明の吹き出し（アイコンにマウスを乗せている間だけ出す）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class AcquiredDetail : PanelContainer, IAcquiredDetail
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// アイコンとの間（px）
    /// </summary>
    [Export]
    public float Gap { get; set; } = 12f;

    /// <summary>
    /// 画面の端との間（px）
    /// </summary>
    [Export]
    public float Edge { get; set; } = 16f;
    #endregion Exports

    #region Nodes
    [Node]
    public IInfoEntryView Entry { get; set; } = default!;
    #endregion Nodes

    private Rect2 _icon;

    public void OnReady()
    {
        Resized += Place;
        MinimumSizeChanged += Fit;
    }

    /// <inheritdoc/>
    public void ShowFor(InfoEntry entry, Rect2 icon)
    {
        _icon = icon;
        Entry.Apply(entry, compact: true);
        Show();
        Fit();
        Place();
    }

    /// <summary>
    /// 中身に合わせて縮める（本文の折り返しは幅が決まってから確定するので、必要な大きさが変わるたびに呼ぶ）
    /// </summary>
    private void Fit() => ResetSize();

    /// <summary>
    /// アイコンの右に、画面からはみ出さないように置く
    /// </summary>
    private void Place()
    {
        Vector2 limit = GetViewportRect().Size - Size - new Vector2(Edge, Edge);
        GlobalPosition = new Vector2(
            Mathf.Min(_icon.End.X + Gap, limit.X),
            Mathf.Clamp(_icon.Position.Y, Edge, Mathf.Max(Edge, limit.Y)));
    }

    public void OnExitTree()
    {
        Resized -= Place;
        MinimumSizeChanged -= Fit;
    }
}
