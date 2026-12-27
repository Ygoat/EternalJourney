namespace EternalJourney.Common.Effects;

using Godot;

/// <summary>
/// 効果をドット絵に揃えるための共通部品（1ドット = DOT px）。
/// 画像は共有の材質で、線や円は四角いドットで描く
/// </summary>
public static class PixelFx
{
    /// <summary>
    /// 1ドットの大きさ（px）
    /// </summary>
    public const float DOT = 2f;

    /// <summary>
    /// 円周に並べるドットの数の上限（大きな輪で描画が重くならないようにする）
    /// </summary>
    private const int MAX_RING_DOTS = 360;

    private static Material? _mix;
    private static Material? _add;

    /// <summary>
    /// 通常の重ね方の材質（煙・火球など）
    /// </summary>
    public static Material Mix => _mix ??= GD.Load<Material>("res://assets/pixel/fx/fx_mix.tres");

    /// <summary>
    /// 加算の材質（光・火花など）
    /// </summary>
    public static Material Add => _add ??= GD.Load<Material>("res://assets/pixel/fx/fx_add.tres");

    /// <summary>
    /// ドットの格子に合わせる
    /// </summary>
    public static Vector2 Snap(Vector2 position) => (position / DOT).Round() * DOT;

    /// <summary>
    /// 四角いドットを1つ描く
    /// </summary>
    /// <param name="canvas">描く先（_Draw の中で呼ぶ）</param>
    /// <param name="center">中心</param>
    /// <param name="dots">一辺のドット数</param>
    /// <param name="color">色</param>
    public static void DrawDot(CanvasItem canvas, Vector2 center, int dots, Color color)
    {
        float size = Mathf.Max(1, dots) * DOT;
        canvas.DrawRect(new Rect2(Snap(center - Vector2.One * size / 2f), new Vector2(size, size)), color);
    }

    /// <summary>
    /// 塗りつぶした円を、横1ドット幅の帯を積んで描く
    /// </summary>
    public static void DrawDisc(CanvasItem canvas, Vector2 center, float radius, Color color)
    {
        Vector2 origin = Snap(center);
        int rows = Mathf.Max(1, Mathf.RoundToInt(radius / DOT));
        for (int row = -rows; row < rows; row++)
        {
            float y = (row + 0.5f) / rows;
            int half = Mathf.RoundToInt(rows * Mathf.Sqrt(Mathf.Max(0f, 1f - y * y)));
            if (half > 0)
            {
                canvas.DrawRect(new Rect2(origin + new Vector2(-half, row) * DOT, new Vector2(half * 2, 1) * DOT), color);
            }
        }
    }

    /// <summary>
    /// 円周をドットで描く
    /// </summary>
    /// <param name="canvas">描く先（_Draw の中で呼ぶ）</param>
    /// <param name="center">中心</param>
    /// <param name="radius">半径（px）</param>
    /// <param name="dots">線の太さ（ドット数）</param>
    /// <param name="color">色</param>
    public static void DrawRing(CanvasItem canvas, Vector2 center, float radius, int dots, Color color)
    {
        int count = Mathf.Clamp(Mathf.CeilToInt(Mathf.Tau * radius / (Mathf.Max(1, dots) * DOT)), 8, MAX_RING_DOTS);
        for (int i = 0; i < count; i++)
        {
            DrawDot(canvas, center + Vector2.FromAngle(i * Mathf.Tau / count) * radius, dots, color);
        }
    }
}
