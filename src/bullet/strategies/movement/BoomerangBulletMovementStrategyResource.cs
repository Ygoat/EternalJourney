namespace EternalJourney.Bullet.Strategies.Movement;

using Godot;

/// <summary>
/// ブーメラン移動戦略リソース
/// </summary>
[GlobalClass]
public partial class BoomerangBulletMovementStrategyResource : BulletMovementStrategyResource
{
    /// <summary>
    /// 折り返すまでの時間（秒）
    /// </summary>
    [Export]
    public float TurnTime { get; set; } = 0.7f;

    public override IBulletMovementStrategy CreateStrategy() => new BoomerangBulletMovement(TurnTime);
}
