namespace EternalJourney.Bullet.Strategies.Movement;

using Godot;

/// <summary>
/// 蛇行移動戦略リソース
/// </summary>
[GlobalClass]
public partial class WaveBulletMovementStrategyResource : BulletMovementStrategyResource
{
    /// <summary>
    /// 左右に振れる幅（px）
    /// </summary>
    [Export]
    public float Amplitude { get; set; } = 60f;

    /// <summary>
    /// 1往復の時間（秒）
    /// </summary>
    [Export]
    public float Period { get; set; } = 0.6f;

    public override IBulletMovementStrategy CreateStrategy() => new WaveBulletMovement(Amplitude, Period);
}
