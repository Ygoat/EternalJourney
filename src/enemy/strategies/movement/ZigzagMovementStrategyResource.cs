namespace EternalJourney.Enemy.Strategies.Movement;

using Godot;

/// <summary>
/// 疾走機の移動戦略リソース
/// </summary>
[GlobalClass]
public partial class ZigzagMovementStrategyResource : EnemyMovementStrategyResource
{
    /// <summary>
    /// 次に切り返すまでの時間（秒）
    /// </summary>
    [Export]
    public float LegDuration { get; set; } = 0.8f;

    /// <summary>
    /// 船へ向かう線から左右へそれる角度（度）
    /// </summary>
    [Export]
    public float AngleDeg { get; set; } = 62f;

    public override IMovementStrategy CreateStrategy() => new ZigzagMovementStrategy(LegDuration, AngleDeg);
}
