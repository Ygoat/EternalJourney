namespace EternalJourney.EnemyArm.Spray;

using EternalJourney.Ship;
using Godot;

/// <summary>
/// 放射が船体に届くかの計算（純粋関数）
/// </summary>
public static class SprayStrike
{
    /// <summary>
    /// 扇の中心から左右へ、何本ずつ調べるか
    /// </summary>
    private const int RAYS = 2;

    /// <summary>
    /// 扇の中で船体に当たる位置（中心に近いものを優先する。届かなければ null）
    /// </summary>
    /// <param name="hull">船体の輪郭</param>
    /// <param name="from">放射の根元</param>
    /// <param name="angle">向き（ラジアン）</param>
    /// <param name="spreadDeg">扇の開き（度）</param>
    /// <param name="reach">届く距離（px）</param>
    public static Vector2? Find(ShipHull hull, Vector2 from, float angle, float spreadDeg, float reach)
    {
        for (int i = 0; i <= RAYS; i++)
        {
            float offset = Mathf.DegToRad(spreadDeg / 2f) * i / RAYS;
            Vector2? hit = hull.RayHit(from, Vector2.FromAngle(angle + offset), reach)
                ?? hull.RayHit(from, Vector2.FromAngle(angle - offset), reach);
            if (hit != null)
            {
                return hit;
            }
        }
        return null;
    }
}
