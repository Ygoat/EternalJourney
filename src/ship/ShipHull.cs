namespace EternalJourney.Ship;

using Godot;

/// <summary>
/// 船体の輪郭（角の丸い長方形）。敵が船体に重ならないようにするために使う
/// </summary>
/// <param name="Center">中心</param>
/// <param name="Rotation">傾き（ラジアン）</param>
/// <param name="HalfSize">中心から縁までの大きさ</param>
/// <param name="CornerRadius">角の丸み</param>
public readonly record struct ShipHull(Vector2 Center, float Rotation, Vector2 HalfSize, float CornerRadius)
{
    /// <summary>
    /// 船体の縁までの距離（中にいれば負）
    /// </summary>
    public float Distance(Vector2 position)
    {
        Vector2 q = FromCorner(ToLocal(position));
        return new Vector2(Mathf.Max(q.X, 0f), Mathf.Max(q.Y, 0f)).Length() + Mathf.Min(Mathf.Max(q.X, q.Y), 0f) - CornerRadius;
    }

    /// <summary>
    /// 船体から離れる向き（長さ1）
    /// </summary>
    public Vector2 Outward(Vector2 position)
    {
        Vector2 local = ToLocal(position);
        Vector2 q = FromCorner(local);
        var side = new Vector2(local.X < 0f ? -1f : 1f, local.Y < 0f ? -1f : 1f);
        Vector2 outward = q.X > 0f || q.Y > 0f
            ? new Vector2(Mathf.Max(q.X, 0f), Mathf.Max(q.Y, 0f)).Normalized()
            : q.X > q.Y ? Vector2.Right : Vector2.Down;
        return (outward * side).Rotated(Rotation);
    }

    /// <summary>
    /// 外から狙って撃ったとき、最初に船体の縁へ当たる位置（当たらなければ狙った位置）
    /// </summary>
    public Vector2 EntryPoint(Vector2 from, Vector2 aim) =>
        RayHit(from, from.DirectionTo(aim), from.DistanceTo(aim)) ?? aim;

    /// <summary>
    /// まっすぐ撃ったとき、最初に船体の縁へ当たる位置（当たらなければ null）
    /// </summary>
    /// <param name="from">撃つ位置</param>
    /// <param name="dir">向き（長さ1）</param>
    /// <param name="length">届く距離（px）</param>
    public Vector2? RayHit(Vector2 from, Vector2 dir, float length)
    {
        float at = 0f;
        for (int i = 0; i < ENTRY_STEPS && at < length; i++)
        {
            float gap = Distance(from + (dir * at));
            if (gap <= 0.5f)
            {
                return from + (dir * at);
            }
            // 縁までの距離だけ進んでも、縁を飛び越えることはない
            at += gap;
        }
        return null;
    }

    /// <summary>
    /// 縁を探すときに進む回数の上限
    /// </summary>
    private const int ENTRY_STEPS = 32;

    /// <summary>
    /// 船体の中心から見た位置を、画面の位置に直す
    /// </summary>
    public Vector2 ToGlobal(Vector2 local) => Center + local.Rotated(Rotation);

    /// <summary>
    /// 画面の位置を、船体の中心から見た位置に直す（船の傾きも除く）
    /// </summary>
    public Vector2 ToLocal(Vector2 position) => (position - Center).Rotated(-Rotation);

    /// <summary>
    /// 角の丸みの中心から見た位置（右下の角に折りたたんだもの）
    /// </summary>
    private Vector2 FromCorner(Vector2 local) => local.Abs() - HalfSize + (Vector2.One * CornerRadius);
}
