namespace EternalJourney.Enemy.Strategies.Movement;

using Godot;

/// <summary>
/// ボス用の移動戦略。目標から一定距離まで近づいたら止まり、左右にゆっくり揺れ続ける
/// </summary>
public class HoverMovementStrategy : IMovementStrategy
{
    private readonly float _hoverDistance;

    private readonly float _swaySpeed;

    private readonly float _swayFrequency;

    private Vector2 _target;

    private bool _arrived;

    private float _arrivedTime;

    /// <param name="hoverDistance">目標からこの距離で止まる（px）</param>
    /// <param name="swaySpeed">左右に揺れる速さ（px/フレーム）</param>
    /// <param name="swayFrequency">揺れの速さ（ラジアン/秒）</param>
    public HoverMovementStrategy(float hoverDistance = 360f, float swaySpeed = 1.2f, float swayFrequency = 0.8f)
    {
        _hoverDistance = hoverDistance;
        _swaySpeed = swaySpeed;
        _swayFrequency = swayFrequency;
    }

    public void Initialize(Vector2 targetPosition)
    {
        _target = targetPosition;
        _arrived = false;
        _arrivedTime = 0f;
    }

    public Vector2 CalculateMovement(Vector2 currentPosition, Vector2 direction, float speed, float elapsedTime)
    {
        if (!_arrived)
        {
            if (currentPosition.DistanceTo(_target) > _hoverDistance)
            {
                return direction.Normalized() * speed;
            }
            _arrived = true;
            _arrivedTime = elapsedTime;
        }
        // 進んできた向きと直角の方向に、行ったり来たりする
        Vector2 side = direction.Normalized().Orthogonal();
        return side * Mathf.Sin((elapsedTime - _arrivedTime) * _swayFrequency) * _swaySpeed;
    }

    public void Reset()
    {
        _arrived = false;
        _arrivedTime = 0f;
    }
}
