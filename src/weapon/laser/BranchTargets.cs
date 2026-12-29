namespace EternalJourney.Weapon.Laser;

using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// 分岐レーザーの枝の行き先選び
/// </summary>
public static class BranchTargets
{
    /// <summary>
    /// 枝の行き先の番号を、起点に近い順に返す
    /// </summary>
    /// <param name="origin">起点（レーザーが当たった敵の位置）</param>
    /// <param name="candidates">候補の位置</param>
    /// <param name="range">枝が届く距離</param>
    /// <param name="count">枝の数</param>
    public static IReadOnlyList<int> Pick(Vector2 origin, IReadOnlyList<Vector2> candidates, float range, int count) =>
        Enumerable.Range(0, candidates.Count)
            .Where(i => origin.DistanceTo(candidates[i]) <= range)
            .OrderBy(i => origin.DistanceSquaredTo(candidates[i]))
            .Take(count)
            .ToArray();
}
