namespace EternalJourney.Enemy.Base;

using Godot;

/// <summary>
/// 敵の砲が撃ってよい場所の決まり（純粋関数）
/// </summary>
public static class EnemyFireZone
{
    /// <summary>
    /// 敵の砲が船を探す範囲の倍率。画面のどこからでも船が見えるようにする（撃つかどうかは <see cref="Contains"/> で決める）
    /// </summary>
    public const float RANGE_SCALE = 6f;

    /// <summary>
    /// 撃ってよいか。機体が画面に入りきったら撃ち始め、中心が画面の外へ出るまで撃ち続ける
    /// </summary>
    /// <param name="firing">これまで撃ってよい場所にいたか</param>
    /// <param name="screen">画面の矩形</param>
    /// <param name="position">機体の中心</param>
    /// <param name="radius">機体の半径（px）</param>
    public static bool Contains(bool firing, Rect2 screen, Vector2 position, float radius) =>
        (firing ? screen : screen.Grow(-radius)).HasPoint(position);
}
