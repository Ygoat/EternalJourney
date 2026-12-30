namespace EternalJourney.Enemy.Strategies.Movement;

using Godot;

/// <summary>
/// 分裂体の移動戦略のリソース
/// </summary>
[GlobalClass]
public partial class ScatterMovementStrategyResource : EnemyMovementStrategyResource
{
    /// <summary>
    /// 弾け飛ぶ時間（秒）
    /// </summary>
    [Export]
    public float BurstDuration { get; set; } = 0.5f;

    /// <summary>
    /// 弾け飛ぶ速さ（px/フレーム）
    /// </summary>
    [Export]
    public float BurstSpeed { get; set; } = 5f;

    public override IMovementStrategy CreateStrategy() => new ScatterMovementStrategy(BurstDuration, BurstSpeed);
}
