namespace EternalJourney.Enemy.Strategies.Movement;

using Godot;

/// <summary>
/// 編隊機の移動戦略のリソース
/// </summary>
[GlobalClass]
public partial class SquadMovementStrategyResource : EnemyMovementStrategyResource
{
    /// <summary>
    /// 自分の位置から離れたときに追いつく速さ（移動速度の倍率）
    /// </summary>
    [Export]
    public float Chase { get; set; } = 4f;

    public override IMovementStrategy CreateStrategy() => new SquadMovementStrategy(Chase);
}
