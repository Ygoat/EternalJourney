namespace EternalJourney.Enemy.Strategies.Movement;

using EternalJourney.Cores.Models.Enemy;
using Godot;

/// <summary>
/// 編隊機の移動戦略。隊の中の自分の位置を追いかける（隊形と進み方は SquadFormation が決める）
/// </summary>
public class SquadMovementStrategy : IMovementStrategy
{
    private readonly float _chase;

    private int _index;

    private Vector2 _shipCenter;

    /// <param name="chase">自分の位置から離れたときに追いつく速さ（移動速度の倍率）</param>
    public SquadMovementStrategy(float chase = 4f)
    {
        _chase = chase;
    }

    public void SetFormation(int index, int count, Vector2 shipCenter)
    {
        _index = index;
        _shipCenter = shipCenter;
    }

    public void Initialize(Vector2 targetPosition) { }

    public Vector2 CalculateMovement(Vector2 currentPosition, Vector2 direction, float speed, float elapsedTime)
    {
        Vector2 slot = SquadFormation.LeaderAt(_shipCenter, elapsedTime) + SquadFormation.SlotAt(_index, elapsedTime);
        return (slot - currentPosition).LimitLength(speed * _chase);
    }

    public void Reset() { }
}
