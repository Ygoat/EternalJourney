namespace EternalJourney.Pickup;

using Godot;

/// <summary>
/// 落ちた直後の飛び方
/// </summary>
/// <param name="From">敵を倒した位置</param>
/// <param name="Landing">流れ始める位置</param>
/// <param name="Duration">着くまでの時間（秒）</param>
/// <param name="Bounced">画面の上の方へ跳ね飛ばすか</param>
public readonly record struct PickupFlight(Vector2 From, Vector2 Landing, float Duration, bool Bounced)
{
    /// <summary>
    /// 小さく散らばる距離（px）と時間（秒）
    /// </summary>
    private const float SCATTER_RADIUS = 34f;

    private const float SCATTER_DURATION = 0.28f;

    /// <summary>
    /// 跳ね飛んだものが着く高さ（画面の高さに対する割合）の、真ん中と幅
    /// </summary>
    private const float BOUNCE_HEIGHT = 0.27f;

    private const float BOUNCE_HEIGHT_RANGE = 0.06f;

    /// <summary>
    /// 跳ね飛ぶとき、画面の横の中央へ寄せる割合（パルスの届く範囲に入れる）
    /// </summary>
    private const float BOUNCE_CENTERING = 0.35f;

    private const float BOUNCE_SPREAD = 70f;

    private const float BOUNCE_DURATION = 0.85f;

    /// <summary>
    /// 画面の端から離す距離（px）
    /// </summary>
    private const float MARGIN = 36f;

    /// <summary>
    /// 倒した位置から飛び方を決める。画面の半分より下なら、下に流れ切る前に集められるよう上へ跳ね飛ばす
    /// </summary>
    /// <param name="from">敵を倒した位置</param>
    /// <param name="playArea">画面の矩形</param>
    /// <param name="scatter">散らばる向きと強さ（各軸 -1〜1）</param>
    public static PickupFlight Plan(Vector2 from, Rect2 playArea, Vector2 scatter)
    {
        Vector2 center = playArea.GetCenter();
        bool bounced = from.Y > center.Y;
        Vector2 landing = bounced
            ? new Vector2(
                Mathf.Lerp(from.X, center.X, BOUNCE_CENTERING) + (scatter.X * BOUNCE_SPREAD),
                playArea.Position.Y + (playArea.Size.Y * (BOUNCE_HEIGHT + (scatter.Y * BOUNCE_HEIGHT_RANGE))))
            : from + (scatter * SCATTER_RADIUS);
        landing.X = Mathf.Clamp(landing.X, playArea.Position.X + MARGIN, playArea.End.X - MARGIN);
        return new PickupFlight(from, landing, bounced ? BOUNCE_DURATION : SCATTER_DURATION, bounced);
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
