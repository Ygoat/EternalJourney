namespace EternalJourney.Common.Effects;

using Godot;

/// <summary>
/// 敵から敵へ飛び移る稲妻の線（すぐに消える演出）
/// </summary>
public static class LightningArc
{
    /// <summary>
    /// 折れ線の、途中の点の数
    /// </summary>
    private const int SEGMENTS = 5;

    /// <summary>
    /// 折れ線が左右に振れる幅（px）
    /// </summary>
    private const float JITTER = 9f;

    /// <summary>
    /// 稲妻を描く
    /// </summary>
    /// <param name="parent">線を置くノード</param>
    /// <param name="from">始まり（グローバル座標）</param>
    /// <param name="to">終わり（グローバル座標）</param>
    /// <param name="color">色</param>
    /// <param name="thickness">太さ（px）</param>
    /// <param name="duration">消えるまでの時間（秒）</param>
    public static void Draw(Node parent, Vector2 from, Vector2 to, Color color, float thickness, float duration)
    {
        Vector2 side = from.DirectionTo(to).Orthogonal();
        var points = new Vector2[SEGMENTS + 1];
        for (int i = 0; i <= SEGMENTS; i++)
        {
            bool end = i is 0 or SEGMENTS;
            float jitter = end ? 0f : (float)GD.RandRange(-JITTER, JITTER);
            points[i] = from.Lerp(to, i / (float)SEGMENTS) + (side * jitter);
        }
        // 太く淡いにじみと、白に近い芯を重ねる
        foreach ((float width, Color tint) in new[]
        {
            (thickness * 2f, new Color(color, 0.4f)),
            (thickness * 0.6f, color.Lerp(Colors.White, 0.6f)),
        })
        {
            var line = new Line2D { Points = points, Width = width, DefaultColor = tint, Material = PixelFx.Add, TopLevel = true, ZIndex = 1 };
            parent.AddChild(line);
            Tween tween = line.CreateTween();
            tween.TweenProperty(line, "modulate:a", 0f, duration);
            tween.TweenCallback(Callable.From(line.QueueFree));
        }
    }
}
