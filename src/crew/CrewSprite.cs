namespace EternalJourney.Crew;

using Godot;

/// <summary>
/// クルーの動き
/// </summary>
public enum CrewPose
{
    /// <summary>
    /// 立っている（ときどきまばたきする）
    /// </summary>
    Idle,

    /// <summary>
    /// 歩いている
    /// </summary>
    Walk,

    /// <summary>
    /// 作業している（銃座の操作・修理）
    /// </summary>
    Work,
}

/// <summary>
/// クルー1人のドット絵（横に6コマ並んだ画像: 待機2・歩行2・作業2）。コマ送りだけを行う表示部品
/// </summary>
public partial class CrewSprite : Sprite2D
{
    private const int FRAMES = 6;
    private const float WALK_FRAME_TIME = 0.14f;
    private const float WORK_FRAME_TIME = 0.32f;
    private const float BLINK_INTERVAL = 2.6f;
    private const float BLINK_TIME = 0.14f;

    private float _time;

    /// <summary>
    /// 今の動き
    /// </summary>
    public CrewPose Pose { get; set; }

    /// <summary>
    /// 画像を読み込んで作る
    /// </summary>
    /// <param name="spritePath">コマを並べた画像のパス</param>
    public static CrewSprite Create(string spritePath) => new()
    {
        Texture = GD.Load<Texture2D>(spritePath),
        Hframes = FRAMES,
        Scale = Vector2.One * 2f,
        TextureFilter = TextureFilterEnum.Nearest,
        LightMask = 2,
        // 全員が同時にまばたきしないよう、開始位置をずらす
        _time = (float)GD.RandRange(0.0, BLINK_INTERVAL),
    };

    /// <summary>
    /// 進む向きに合わせて左右を向く
    /// </summary>
    public void Face(float x)
    {
        if (!Mathf.IsZeroApprox(x))
        {
            FlipH = x < 0f;
        }
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        Frame = Pose switch
        {
            CrewPose.Walk => 2 + (int)(_time / WALK_FRAME_TIME) % 2,
            CrewPose.Work => 4 + (int)(_time / WORK_FRAME_TIME) % 2,
            _ => _time % BLINK_INTERVAL < BLINK_TIME ? 1 : 0,
        };
    }
}
