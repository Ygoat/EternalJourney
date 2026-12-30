namespace EternalJourney.Enemy.Lancer;

using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// 光線砲の表示（表示だけ）。溜めている間は集まる光と予告線、撃っている間は太いレーザーをドットで描く
/// </summary>
public partial class LancerBeam : Node2D
{
    /// <summary>
    /// 光の色
    /// </summary>
    [Export]
    public Color Color { get; set; } = new(1f, 0.28f, 0.3f);

    /// <summary>
    /// レーザーの太さ（px）
    /// </summary>
    [Export]
    public float Thickness { get; set; } = 34f;

    /// <summary>
    /// 溜めの光が集まり始める距離（px）
    /// </summary>
    private const float GATHER_RADIUS = 62f;

    /// <summary>
    /// 集まる光の粒の数
    /// </summary>
    private const int GATHER_DOTS = 14;

    /// <summary>
    /// 撃ち終えてから、細くなって消えるまでの時間（秒）
    /// </summary>
    private const float FADE_DURATION = 0.18f;

    private static readonly Color Core = new(1f, 0.95f, 0.9f);

    private float _charge;

    private bool _firing;

    /// <summary>
    /// レーザーの太さの割合（撃ち始めに一気に開き、撃ち終えると細くなる）
    /// </summary>
    private float _open;

    private float _time;

    private Vector2 _end;

    /// <summary>
    /// 溜めか照射の最中か（消えていく間も含む）
    /// </summary>
    public bool IsActive => _charge > 0f || _firing || _open > 0f;

    public void SetCharge(float ratio) => _charge = ratio;

    public void SetFiring(bool active)
    {
        _firing = active;
        if (active)
        {
            _open = 1.5f;
        }
    }

    public void AimAt(Vector2 globalPosition) => _end = ToLocal(globalPosition);

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _open = Mathf.MoveToward(_open, _firing ? 1f : 0f, (float)delta / FADE_DURATION);
        Visible = IsActive;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_charge > 0f)
        {
            DrawCharge();
        }
        if (_open > 0f)
        {
            DrawBeam();
        }
    }

    private void DrawCharge()
    {
        // 予告線: 溜まるほど濃く、間隔の詰まった点線になる
        float length = _end.Length();
        float step = Mathf.Lerp(30f, 12f, _charge);
        var line = new Color(Color, 0.25f + (0.6f * _charge));
        for (float at = _time * 90f % step; at < length; at += step)
        {
            PixelFx.DrawDot(this, _end * (at / length), _charge > 0.75f ? 3 : 2, line);
        }
        // 狙われている部位に、縮んでいく照準の輪
        PixelFx.DrawRing(this, _end, Mathf.Lerp(44f, 14f, _charge), 2, line);
        // 砲口へ集まる光の粒と、大きくなる玉
        for (int i = 0; i < GATHER_DOTS; i++)
        {
            float t = Mathf.PosMod((i * 0.37f) + (_time * 1.6f), 1f);
            Vector2 from = Vector2.FromAngle(i * Mathf.Tau * 0.382f) * GATHER_RADIUS * (1f - t);
            PixelFx.DrawDot(this, from, t > 0.6f ? 2 : 3, new Color(Color, t * (0.4f + (0.6f * _charge))));
        }
        float pulse = 1f + (0.12f * Mathf.Sin(_time * 40f));
        PixelFx.DrawDisc(this, Vector2.Zero, 17f * _charge * pulse, new Color(Color, 0.75f));
        PixelFx.DrawDisc(this, Vector2.Zero, 9f * _charge * pulse, Core);
    }

    private void DrawBeam()
    {
        float length = _end.Length();
        float width = Thickness * _open * (1f + (0.1f * Mathf.Sin(_time * 55f)));
        PixelFx.DrawDisc(this, Vector2.Zero, width * 0.62f, new Color(Color, 0.8f));
        DrawSetTransform(Vector2.Zero, _end.Angle());
        DrawBand(length, width * 1.6f, new Color(Color, 0.16f));
        DrawBand(length, width, new Color(Color, 0.55f));
        DrawBand(length, width * 0.6f, new Color(1f, 0.62f, 0.45f, 0.9f));
        DrawBand(length, width * 0.3f, Core);
        // 縁を流れる光の筋
        for (float at = _time * 900f % 46f; at < length; at += 46f)
        {
            float side = Mathf.Sin(at * 0.7f) * width * 0.45f;
            DrawRect(new Rect2(PixelFx.Snap(new Vector2(at, side)), new Vector2(18f, PixelFx.DOT)), new Color(Core, 0.8f));
        }
        DrawSetTransform(Vector2.Zero);
        // 着弾点の閃光
        float burst = width * (0.9f + (0.25f * Mathf.Sin(_time * 70f)));
        PixelFx.DrawDisc(this, _end, burst, new Color(Color, 0.5f));
        PixelFx.DrawDisc(this, _end, burst * 0.5f, Core);
    }

    private void DrawBand(float length, float width, Color color)
    {
        float half = Mathf.Max(1f, Mathf.Round(width / 2f / PixelFx.DOT)) * PixelFx.DOT;
        DrawRect(new Rect2(0f, -half, length, half * 2f), color);
    }
}
