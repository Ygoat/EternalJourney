namespace EternalJourney.Enemy.Strategies.Movement;

using Godot;

/// <summary>
/// ボス用のホバー移動戦略のリソース
/// </summary>
[GlobalClass]
public partial class HoverMovementStrategyResource : EnemyMovementStrategyResource
{
    /// <summary>
    /// 目標からこの距離で止まる（px）
    /// </summary>
    [Export]
    public float HoverDistance { get; set; } = 360f;

    /// <summary>
    /// 左右に揺れる速さ（px/フレーム）
    /// </summary>
    [Export]
    public float SwaySpeed { get; set; } = 1.2f;

    /// <summary>
    /// 揺れの速さ（ラジアン/秒）
    /// </summary>
    [Export]
    public float SwayFrequency { get; set; } = 0.8f;

    public override IMovementStrategy CreateStrategy() => new HoverMovementStrategy(HoverDistance, SwaySpeed, SwayFrequency);
}
