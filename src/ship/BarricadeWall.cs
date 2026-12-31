namespace EternalJourney.Ship;

using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// 増幅バリケード: 4つの砲台の前に1枚ずつ出す、弧の形の盾
/// </summary>
public partial class BarricadeWall : Node2D
{
    /// <summary>
    /// 砲台の位置（船の中心から。px）
    /// </summary>
    private static readonly Vector2 _turret = new(90f, 154f);

    /// <summary>
    /// 砲台から盾までの距離（px）と、盾の広がり（度）
    /// </summary>
    private const float DISTANCE = 58f;

    private const float ARC_DEG = 96f;

    private const float RAISE_TIME = 0.3f;

    private static readonly Color _color = new(0.35f, 0.95f, 0.85f);

    private Tween? _tween;

    public override void _Ready()
    {
        Material = PixelFx.Add;
        Visible = false;
    }

    /// <summary>
    /// 盾を立てる／下ろす
    /// </summary>
    public void SetRaised(bool raised)
    {
        if (raised == Visible)
        {
            return;
        }
        _tween?.Kill();
        _tween = CreateTween();
        if (raised)
        {
            Visible = true;
            Modulate = new Color(1f, 1f, 1f, 0f);
            _tween.TweenProperty(this, "modulate:a", 1f, RAISE_TIME);
            return;
        }
        _tween.TweenProperty(this, "modulate:a", 0f, RAISE_TIME);
        _tween.TweenCallback(Callable.From(() => Visible = false));
    }

    public override void _Draw()
    {
        foreach (Vector2 side in new[] { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f) })
        {
            Vector2 turret = _turret * side;
            // 船の中心から見て外側を向く
            DrawPlate(turret, new Vector2(side.X, side.Y).Angle());
        }
    }

    private void DrawPlate(Vector2 center, float facing)
    {
        float half = Mathf.DegToRad(ARC_DEG) / 2f;
        const int STEPS = 44;
        for (int i = 0; i <= STEPS; i++)
        {
            float rate = (float)i / STEPS;
            Vector2 toward = Vector2.FromAngle(facing + Mathf.Lerp(-half, half, rate));
            // 端ほど薄くする
            float alpha = Mathf.Sin(rate * Mathf.Pi);
            PixelFx.DrawDot(this, center + (toward * DISTANCE), 2, new Color(_color.Lerp(Colors.White, 0.35f), 0.4f + (0.6f * alpha)));
            PixelFx.DrawDot(this, center + (toward * (DISTANCE - 7f)), 3, new Color(_color, 0.3f * alpha));
        }
    }
}
