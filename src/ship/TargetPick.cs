namespace EternalJourney.Ship;

using System.Collections.Generic;
using Godot;

/// <summary>
/// 狙う位置の選び方
/// </summary>
public static class TargetPick
{
    /// <summary>
    /// from からいちばん近い点の番号（同じ距離なら先のもの）
    /// </summary>
    public static int NearestIndex(Vector2 from, IReadOnlyList<Vector2> points)
    {
        int nearest = 0;
        for (int i = 1; i < points.Count; i++)
        {
            if (from.DistanceSquaredTo(points[i]) < from.DistanceSquaredTo(points[nearest]))
            {
                nearest = i;
            }
        }
        return nearest;
    }
}
