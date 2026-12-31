namespace EternalJourney.Enemy.Strategies.Movement;

using Godot;

/// <summary>
/// 渦巻機の移動戦略リソース
/// </summary>
[GlobalClass]
public partial class SpiralMovementStrategyResource : EnemyMovementStrategyResource
{
    /// <summary>
    /// 一番内側の輪の大きさ（1 が画面の端）
    /// </summary>
    [Export]
    public float InnerSize { get; set; } = 0.68f;

    /// <summary>
    /// 進んだ距離のうち、近づく向きに使う割合
    /// </summary>
    [Export]
    public float Shrink { get; set; } = 0.16f;

    /// <summary>
    /// 去り始めるまでの時間（秒）
    /// </summary>
    [Export]
    public float Stay { get; set; } = 24f;

    public override IMovementStrategy CreateStrategy() => new SpiralMovementStrategy(InnerSize, Shrink, Stay);
}
