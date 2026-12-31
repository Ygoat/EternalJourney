namespace EternalJourney.Enemy.Strategies.Movement;

using Godot;

/// <summary>
/// 疾走機の移動戦略。船へ向かう線の左右へ、一定の時間ごとに切り返しながら走り続ける
/// </summary>
public class ZigzagMovementStrategy : IMovementStrategy
{
    private readonly float _legDuration;

    private readonly float _angle;

    /// <param name="legDuration">次に切り返すまでの時間（秒）</param>
    /// <param name="angleDeg">船へ向かう線から左右へそれる角度（度）</param>
    public ZigzagMovementStrategy(float legDuration = 0.8f, float angleDeg = 62f)
    {
        _legDuration = legDuration;
        _angle = Mathf.DegToRad(angleDeg);
    }

    public void Initialize(Vector2 targetPosition) { }

    public Vector2 CalculateMovement(Vector2 currentPosition, Vector2 direction, float speed, float elapsedTime)
    {
        // 最初の1回だけ半分の長さにして、線の左右へ同じだけ振れるようにする
        int leg = Mathf.FloorToInt((elapsedTime / _legDuration) + 0.5f);
        return direction.Normalized().Rotated(leg % 2 == 0 ? _angle : -_angle) * speed;
    }

    public void Reset() { }
}
