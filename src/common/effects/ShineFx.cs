namespace EternalJourney.Common.Effects;

using Godot;

/// <summary>
/// 親の上に重ねて輝かせる効果。外へにじむ光の縁・斜めに走る照り・きらめく星で光らせる（明滅はさせない）
/// </summary>
public partial class ShineFx : Control
{
    /// <summary>
    /// 光の色
    /// </summary>
    [Export]
    public Color ShineColor { get; set; } = new(1f, 0.85f, 0.4f);

    /// <summary>
    /// 照りが端から端まで走る間隔（秒）
    /// </summary>
    [Export]
    public float SweepInterval { get; set; } = 2.2f;

    /// <summary>
    /// きらめく星の数
    /// </summary>
    [Export]
    public int StarCount { get; set; } = 6;

    private const float SWEEP_TIME = 1.1f;
    private const float STAR_TIME = 1.3f;
    private const int HALO_STEPS = 6;
    private const float FADE_IN = 0.35f;

    private float _time;

    /// <summary>
    /// 輝かせる／止める
    /// </summary>
    public void SetActive(bool active)
    {
        if (active == Visible)
        {
            return;
        }
        _time = 0f;
        Visible = active;
        SetProcess(active);
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        Visible = false;
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        float strength = Mathf.Min(1f, _time / FADE_IN);
        DrawHalo(strength);
        // 全体をうっすら明るくする
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(ShineColor, 0.14f * strength));
        DrawSweep(strength);
        DrawStars(strength);
    }

    /// <summary>
    /// 外側ににじむ光。1ドットずつ外へ広げた枠を、外ほど薄く重ねる
    /// </summary>
    private void DrawHalo(float strength)
    {
        for (int i = 0; i < HALO_STEPS; i++)
        {
            float grow = (i + 0.5f) * PixelFx.DOT;
            float fade = 1f - i / (float)HALO_STEPS;
            DrawRect(new Rect2(Vector2.Zero, Size).Grow(grow), new Color(ShineColor, 0.55f * fade * fade * strength), false, PixelFx.DOT);
        }
    }

    /// <summary>
    /// 斜めの照り。横1ドットの帯を1段ずつずらして積む
    /// </summary>
    private void DrawSweep(float strength)
    {
        float t = _time % SweepInterval / SWEEP_TIME;
        if (t > 1f)
        {
            return;
        }
        float slant = Size.Y;
        float head = Mathf.Lerp(-40f, Size.X + slant + 40f, t);
        foreach ((float offset, float width, float alpha) in new[] { (0f, 26f, 0.35f), (7f, 12f, 0.55f), (-22f, 6f, 0.4f) })
        {
            for (float y = 0f; y < Size.Y; y += PixelFx.DOT)
            {
                float x = Mathf.Round((head + offset - y) / PixelFx.DOT) * PixelFx.DOT;
                float from = Mathf.Clamp(x, 0f, Size.X);
                float to = Mathf.Clamp(x + width, 0f, Size.X);
                if (to > from)
                {
                    DrawRect(new Rect2(from, y, to - from, PixelFx.DOT), new Color(1f, 1f, 1f, alpha * strength));
                }
            }
        }
    }

    /// <summary>
    /// 縁に現れては消える十字の星
    /// </summary>
    private void DrawStars(float strength)
    {
        for (int i = 0; i < StarCount; i++)
        {
            float clock = _time / STAR_TIME + i / (float)StarCount;
            int turn = Mathf.FloorToInt(clock);
            float life = Mathf.Sin((clock - turn) * Mathf.Pi);
            // 現れるたびに場所を変える
            float x = Hash(i * 7 + turn * 13) * Size.X;
            float y = i % 2 == 0 ? Hash(i + turn * 5) * 6f : Size.Y - Hash(i + turn * 3) * 6f;
            int arm = Mathf.RoundToInt(5f * life);
            for (int k = -arm; k <= arm; k++)
            {
                var color = new Color(1f, 1f, 0.9f, (1f - Mathf.Abs(k) / (arm + 1f)) * strength);
                PixelFx.DrawDot(this, new Vector2(x + k * PixelFx.DOT, y), 1, color);
                PixelFx.DrawDot(this, new Vector2(x, y + k * PixelFx.DOT), 1, color);
            }
        }
    }

    private static float Hash(int n) => Mathf.PosMod(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);
}
