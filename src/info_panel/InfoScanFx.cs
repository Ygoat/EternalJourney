namespace EternalJourney.InfoPanel;

using Godot;

/// <summary>
/// 説明パネルの内容が切り替わったときに、上から下へ走る光の帯（走査線）を重ねて描く
/// </summary>
public partial class InfoScanFx : Control
{
    /// <summary>
    /// 帯が上から下まで走る時間（秒）
    /// </summary>
    [Export]
    public float Duration { get; set; } = 0.45f;

    /// <summary>
    /// 帯の色
    /// </summary>
    [Export]
    public Color BandColor { get; set; } = new(0.35f, 0.85f, 1f);

    /// <summary>
    /// 帯の高さ（px）
    /// </summary>
    [Export]
    public float BandHeight { get; set; } = 70f;

    private float _age = float.MaxValue;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        // パネルの外にはみ出して描かない
        ClipContents = true;
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        SetProcess(false);
    }

    /// <summary>
    /// 走査線を最初から走らせる
    /// </summary>
    public void Play()
    {
        _age = 0f;
        SetProcess(true);
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= Duration)
        {
            SetProcess(false);
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_age >= Duration)
        {
            return;
        }
        float t = _age / Duration;
        float ease = 1f - (1f - t) * (1f - t);
        float y = Mathf.Lerp(-BandHeight, Size.Y + BandHeight * 0.3f, ease);
        float fade = 1f - t * 0.6f;
        // 帯は下端が明るく、上へ行くほど薄れる（縦に数段重ねてグラデーションにする）
        const int steps = 10;
        for (int i = 0; i < steps; i++)
        {
            float a = (i + 1) / (float)steps;
            float h = BandHeight / steps;
            DrawRect(new Rect2(0f, y - BandHeight + i * h, Size.X, h), new Color(BandColor, 0.16f * a * a * fade));
        }
        // 先頭の明るい線
        DrawRect(new Rect2(0f, y - 1.5f, Size.X, 3f), new Color(1f, 1f, 1f, 0.55f * fade));
        // 左端の光（パネルの太い枠と重ねる）
        DrawRect(new Rect2(0f, y - BandHeight * 0.6f, 4f, BandHeight * 0.6f), new Color(BandColor, 0.8f * fade));
    }
}
