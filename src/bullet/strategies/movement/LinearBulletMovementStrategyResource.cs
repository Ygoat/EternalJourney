namespace EternalJourney.Bullet.Strategies.Movement;

using Godot;

/// <summary>
/// 直線移動戦略リソース
/// </summary>
[GlobalClass]
public partial class LinearBulletMovementStrategyResource : BulletMovementStrategyResource
{
    /// <summary>
    /// 撃った直後の速さの割合
    /// </summary>
    [Export]
    public float StartSpeedRate { get; set; } = 1f;

    /// <summary>
    /// 速さが変わりきった後の割合（0 ならその場に止まる）
    /// </summary>
    [Export]
    public float EndSpeedRate { get; set; } = 1f;

    /// <summary>
    /// 速さが変わりきるまでの時間（秒。0 なら最初から一定）
    /// </summary>
    [Export]
    public float RampTime { get; set; }

    public override IBulletMovementStrategy CreateStrategy() => new LinearBulletMovement(StartSpeedRate, EndSpeedRate, RampTime);
}
