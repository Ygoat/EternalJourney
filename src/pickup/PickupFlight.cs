namespace EternalJourney.Pickup;

using EternalJourney.Ship;
using Godot;

/// <summary>
/// 落ちた直後の飛び方
/// </summary>
/// <param name="From">敵を倒した位置</param>
/// <param name="Landing">流れ始める位置</param>
/// <param name="Duration">着くまでの時間（秒）</param>
/// <param name="Bounced">上へ跳ね飛ばすか</param>
/// <param name="OnHull">船体の上に着くか（着いたら、そのまま船が回収する）</param>
public readonly record struct PickupFlight(Vector2 From, Vector2 Landing, float Duration, bool Bounced, bool OnHull = false)
{
    /// <summary>
    /// 小さく散らばる距離（px）と時間（秒）
    /// </summary>
    private const float SCATTER_RADIUS = 34f;

    private const float SCATTER_DURATION = 0.28f;

    /// <summary>
    /// 跳ね飛んだものが着く一番高い所（船首からの距離。一番低い所は船尾）
    /// </summary>
    private const float ABOVE_BOW = 220f;

    /// <summary>
    /// 船の脇で倒したときも、必ずこれだけは上がる距離（px）
    /// </summary>
    private const float MIN_RISE = 80f;

    /// <summary>
    /// 真上へ跳ね飛ぶとき、同時に落ちた物どうしが重ならないように横へずらす距離（px）
    /// </summary>
    private const float BOUNCE_SPREAD = 14f;

    private const float BOUNCE_DURATION = 0.85f;

    /// <summary>
    /// 跳ね飛び始めてから、パルスで引き寄せられるようになるまでの時間（秒。勢いが緩み、上がったと分かる頃）
    /// </summary>
    public const float CATCH_TIME = 0.4f;

    /// <summary>
    /// 画面の端から離す距離（px）
    /// </summary>
    private const float MARGIN = 36f;

    /// <summary>
    /// 倒した位置から飛び方を決める。画面の半分より下なら、下に流れ切る前に集められるよう、
    /// 船尾から船首の上までのどこか（ばらばらの高さ）へ、真上に跳ね飛ばす
    /// </summary>
    /// <param name="from">敵を倒した位置</param>
    /// <param name="playArea">画面の矩形</param>
    /// <param name="scatter">散らばる向きと強さ（各軸 -1〜1）</param>
    /// <param name="hull">船体の輪郭</param>
    public static PickupFlight Plan(Vector2 from, Rect2 playArea, Vector2 scatter, ShipHull hull)
    {
        bool bounced = from.Y > playArea.GetCenter().Y;
        Vector2 landing = bounced ? BounceLanding(from, scatter, hull) : from + (scatter * SCATTER_RADIUS);
        landing.X = Mathf.Clamp(landing.X, playArea.Position.X + MARGIN, playArea.End.X - MARGIN);
        return new PickupFlight(from, landing, bounced ? BOUNCE_DURATION : SCATTER_DURATION, bounced,
            OnHull: bounced && hull.Distance(landing) <= 0f);
    }

    private static Vector2 BounceLanding(Vector2 from, Vector2 scatter, ShipHull hull)
    {
        float bow = hull.Center.Y - hull.HalfSize.Y;
        float stern = hull.Center.Y + hull.HalfSize.Y;
        float lowest = Mathf.Min(stern, from.Y - MIN_RISE);
        float y = Mathf.Lerp(bow - ABOVE_BOW, lowest, (scatter.Y + 1f) / 2f);
        return new Vector2(from.X + (scatter.X * BOUNCE_SPREAD), y);
    }

    /// <summary>
    /// 飛び始めてからの時間での位置（勢いよく飛び出し、着く手前で緩む）
    /// </summary>
    public Vector2 At(float elapsed)
    {
        float rest = 1f - Mathf.Clamp(elapsed / Duration, 0f, 1f);
        return From.Lerp(Landing, 1f - (rest * rest * rest));
    }
}
