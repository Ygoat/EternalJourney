namespace EternalJourney.Enemy.Base;

using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Consts;
using Godot;

/// <summary>
/// 近くの敵を物理クエリで探す
/// </summary>
public static class EnemyQuery
{
    /// <summary>
    /// 1回の検索で調べる最大の数
    /// </summary>
    private const int MAX_RESULTS = 32;

    private static readonly CircleShape2D _circle = new();

    /// <summary>
    /// 中心に近い順に、範囲内の敵を返す
    /// </summary>
    /// <param name="world">探す世界</param>
    /// <param name="center">中心</param>
    /// <param name="radius">半径（px）</param>
    /// <param name="count">返す最大の数</param>
    /// <param name="exclude">除く敵</param>
    public static IReadOnlyList<Area2D> Near(
        World2D world, Vector2 center, float radius, int count, IReadOnlyCollection<Area2D>? exclude = null)
    {
        _circle.Radius = radius;
        using var query = new PhysicsShapeQueryParameters2D
        {
            Shape = _circle,
            Transform = new Transform2D(0f, center),
            CollideWithAreas = true,
            CollideWithBodies = false,
            CollisionMask = CollisionEntity.Enemy,
        };
        return world.DirectSpaceState.IntersectShape(query, MAX_RESULTS)
            .Select(hit => hit["collider"].AsGodotObject())
            .OfType<Area2D>()
            // 大きな敵は端だけが範囲に入ることがあるので、中心の距離で見直す
            .Where(area => area is IBaseEnemy && center.DistanceTo(area.GlobalPosition) <= radius && exclude?.Contains(area) != true)
            .OrderBy(area => center.DistanceSquaredTo(area.GlobalPosition))
            .Take(count)
            .ToArray();
    }
}
