namespace EternalJourney.Enemy.Strategies.Movement;

using EternalJourney.Ship;
using Godot;

/// <summary>
/// 船体をよける動き（純粋関数）。船体の下にもぐったり、上を通り過ぎたりしないように、縁に沿って回り込ませる
/// </summary>
public static class HullAvoidance
{
    /// <summary>
    /// 縁に着くどれだけ手前から曲がり始めるか（px）
    /// </summary>
    public const float LOOK_AHEAD = 90f;

    /// <summary>
    /// 船が揺れて近づいてきたときに、1フレームで押し出す距離の上限（px）
    /// </summary>
    private const float MAX_PUSH = 4f;

    /// <summary>
    /// 真正面からぶつかったとみなす、縁に沿った成分の割合。これより小さければ、近い側の角へ回る
    /// </summary>
    private const float HEAD_ON = 0.02f;

    /// <summary>
    /// 縁に沿って回り込むときの速さの倍率（船のそばにとどまって撃ち続ける時間が長くなりすぎないようにする）
    /// </summary>
    private const float SLIDE_BOOST = 1.35f;

    /// <summary>
    /// 1フレームの移動量を、船体に入らないように曲げる
    /// </summary>
    /// <param name="hull">船体の輪郭</param>
    /// <param name="position">現在位置</param>
    /// <param name="move">行きたい移動量</param>
    /// <param name="bodyRadius">機体の半径（px）</param>
    public static Vector2 Steer(ShipHull hull, Vector2 position, Vector2 move, float bodyRadius)
    {
        float gap = hull.Distance(position) - bodyRadius;
        Vector2 outward = hull.Outward(position);
        float inward = -move.Dot(outward);
        if (gap >= LOOK_AHEAD || inward <= 0f)
        {
            return move + Push(gap, outward);
        }
        // 近づくほど船体へ向かう成分を減らし、減らした分は縁に沿った速さに回す
        float speed = move.Length();
        float far = Mathf.Clamp(gap / LOOK_AHEAD, 0f, 1f);
        float approach = inward * far;
        Vector2 along = outward.Orthogonal();
        // 回る向きは進む向きで決める。船の揺れ（傾き）で左右が入れ替わらないよう、傾きを除いて比べる
        float side = move.Dot(along.Rotated(-hull.Rotation));
        if (Mathf.Abs(side) < speed * HEAD_ON)
        {
            side = (position - hull.Center).Dot(along);
        }
        float slide = Mathf.Sqrt(Mathf.Max(0f, (speed * speed) - (approach * approach))) * Mathf.Lerp(SLIDE_BOOST, 1f, far);
        return (-outward * approach) + (along * (side < 0f ? -slide : slide)) + Push(gap, outward);
    }

    /// <summary>
    /// 船体に入る分だけを打ち消す（その場にとどまるボス用。回り込みはしない）
    /// </summary>
    public static Vector2 Block(ShipHull hull, Vector2 position, Vector2 move, float bodyRadius)
    {
        float gap = hull.Distance(position) - bodyRadius;
        Vector2 outward = hull.Outward(position);
        float over = -move.Dot(outward) - Mathf.Max(gap, 0f);
        return move + (outward * Mathf.Max(over, 0f)) + Push(gap, outward);
    }

    private static Vector2 Push(float gap, Vector2 outward) => outward * Mathf.Clamp(-gap, 0f, MAX_PUSH);
}
