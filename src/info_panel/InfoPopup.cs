namespace EternalJourney.InfoPanel;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Ui;
using Godot;

/// <summary>
/// 吹き出しを出す側
/// </summary>
public enum PopupSide
{
    /// <summary>対象の右（上端をそろえる）</summary>
    Right,

    /// <summary>対象の上（中央をそろえる）</summary>
    Above,
}

/// <summary>
/// 説明の吹き出しインターフェース
/// </summary>
public interface IInfoPopup : IPanelContainer
{
    /// <summary>
    /// 対象の横か上に説明を出す
    /// </summary>
    /// <param name="entry">説明</param>
    /// <param name="target">対象の範囲</param>
    /// <param name="side">対象のどちら側に出すか</param>
    void ShowFor(InfoEntry entry, Rect2 target, PopupSide side = PopupSide.Right);
}

/// <summary>
/// 説明の吹き出し（研究のアイコンや掛け合わせの札に、マウスを乗せている間だけ出す）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class InfoPopup : PanelContainer, IInfoPopup
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 対象との間（px）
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

    private Rect2 _target;

    private PopupSide _side;

    public void OnReady()
    {
        Resized += Place;
        MinimumSizeChanged += Fit;
    }

    /// <inheritdoc/>
    public void ShowFor(InfoEntry entry, Rect2 target, PopupSide side = PopupSide.Right)
    {
        _target = target;
        _side = side;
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
    /// 対象の横か上に、画面からはみ出さないように置く
    /// </summary>
    private void Place()
    {
        Vector2 limit = GetViewportRect().Size - Size - new Vector2(Edge, Edge);
        Vector2 place = _side == PopupSide.Right
            ? new Vector2(_target.End.X + Gap, _target.Position.Y)
            : new Vector2(_target.GetCenter().X - (Size.X / 2f), _target.Position.Y - Gap - Size.Y);
        GlobalPosition = place.Clamp(new Vector2(Edge, Edge), limit.Max(new Vector2(Edge, Edge)));
    }

    public void OnExitTree()
    {
        Resized -= Place;
        MinimumSizeChanged -= Fit;
    }
}
