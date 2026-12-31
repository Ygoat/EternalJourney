namespace EternalJourney.Common.Effects;

using System.Linq;
using Godot;

/// <summary>
/// 親の表示を普段は半透明にし、マウスが近づいたときだけはっきり見せる効果
/// </summary>
public partial class HoverFade : Node
{
    /// <summary>
    /// 普段の不透明度
    /// </summary>
    [Export]
    public float IdleAlpha { get; set; } = 0.5f;

    /// <summary>
    /// はっきり見せ始める、表示の端からの距離（px）
    /// </summary>
    [Export]
    public float Reach { get; set; } = 32f;

    /// <summary>
    /// 切り替わるのにかける時間（秒）
    /// </summary>
    [Export]
    public float FadeTime { get; set; } = 0.2f;

    /// <summary>
    /// 切り替わる速さを決めるときの、不透明度の幅の下限
    /// </summary>
    private const float MIN_RANGE = 0.5f;

    private Control _target = default!;

    private bool _active;

    /// <summary>
    /// 最後に分かったマウスの位置（ウィンドウの外にあるときは null）
    /// </summary>
    private Vector2? _mouse;

    /// <summary>
    /// 半透明にし始める／やめる
    /// </summary>
    public void SetActive(bool active)
    {
        _active = active;
        SetProcess(true);
    }

    public override void _Ready()
    {
        _target = GetParent<Control>();
        // 戦闘が止まっている間に動いたマウスも見失わないようにする
        ProcessMode = ProcessModeEnum.Always;
        SetProcess(false);
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouse mouse)
        {
            _mouse = mouse.Position;
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMMouseExit)
        {
            _mouse = null;
        }
    }

    public override void _Process(double delta)
    {
        bool near = _mouse is Vector2 mouse && Area().Grow(Reach).HasPoint(mouse);
        float goal = _active && !near ? IdleAlpha : 1f;
        // 普段からほとんど透けない表示でも、切り替わりが遅くならないようにする
        float step = Mathf.Max(1f - IdleAlpha, MIN_RANGE) * (float)delta / FadeTime;
        _target.Modulate = _target.Modulate with { A = Mathf.MoveToward(_target.Modulate.A, goal, step) };
    }

    /// <summary>
    /// 実際に何かが映っている範囲（親の大きさには、まだ何も並んでいない場所も含まれる）
    /// </summary>
    private Rect2 Area()
    {
        Rect2[] rects = _target.GetChildren().OfType<Control>()
            .Where(child => child.Visible).Select(child => child.GetGlobalRect()).ToArray();
        return rects.Length == 0 ? _target.GetGlobalRect() : rects.Aggregate((all, rect) => all.Merge(rect));
    }
}
