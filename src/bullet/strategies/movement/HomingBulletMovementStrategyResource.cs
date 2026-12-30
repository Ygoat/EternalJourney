namespace EternalJourney.Bullet.Strategies.Movement;

using Godot;

/// <summary>
/// 追尾移動戦略リソース
/// </summary>
[GlobalClass]
public partial class HomingBulletMovementStrategyResource : BulletMovementStrategyResource
{
    /// <summary>
    /// 1秒に曲がれる角度（度）
    /// </summary>
    [Export]
    public float TurnDegPerSec { get; set; } = 240f;

    /// <summary>
    /// 撃ってから曲がり始めるまでの時間（秒）
    /// </summary>
    [Export]
    public float Delay { get; set; }

    /// <summary>
    /// 撃った直後の速さの割合
    /// </summary>
    [Export]
    public float StartSpeedRate { get; set; } = 1f;

    /// <summary>
    /// 加速しきるまでの時間（秒）
    /// </summary>
    [Export]
    public float RampTime { get; set; }

    public override IBulletMovementStrategy CreateStrategy() => new HomingBulletMovement(TurnDegPerSec, Delay, StartSpeedRate, RampTime);
}
