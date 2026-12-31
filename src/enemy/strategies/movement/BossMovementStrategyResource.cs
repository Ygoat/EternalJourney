namespace EternalJourney.Enemy.Strategies.Movement;

using System;
using System.Linq;
using Godot;

/// <summary>
/// ボス用の移動戦略のリソース
/// </summary>
[GlobalClass]
public partial class BossMovementStrategyResource : EnemyMovementStrategyResource
{
    /// <summary>
    /// 使う身のこなし（同じものを2つ入れると、選ばれやすくなる）
    /// </summary>
    [Export]
    public Godot.Collections.Array<BossManeuver> Maneuvers { get; set; } = new();

    /// <summary>
    /// 船の中心から左右の道までの距離（px）
    /// </summary>
    [Export]
    public float SideDistance { get; set; } = 262f;

    /// <summary>
    /// 船の中心から船首側の道までの距離（px）
    /// </summary>
    [Export]
    public float FrontDistance { get; set; } = 350f;

    /// <summary>
    /// 船の中心から船尾側の道までの距離（px）
    /// </summary>
    [Export]
    public float RearDistance { get; set; } = 306f;

    /// <summary>
    /// 構えて攻める時間の基準（秒）
    /// </summary>
    [Export]
    public float HoldDuration { get; set; } = 2.4f;

    public override IMovementStrategy CreateStrategy() => new BossMovementStrategy(
        Maneuvers.ToArray(), SideDistance, FrontDistance, RearDistance, HoldDuration, Random.Shared);
}
