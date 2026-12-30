namespace EternalJourney.Enemy.Strategies.Movement;

using Godot;

/// <summary>
/// 分裂体の移動戦略。はじめに四方へ弾け飛び、勢いがなくなったら目標へまっすぐ突っ込む
/// </summary>
public class ScatterMovementStrategy : IMovementStrategy
{
    private readonly float _burstDuration;

    private readonly float _burstSpeed;

    private Vector2 _target;

    private Vector2 _outward;

    /// <summary>
    /// 弾け終わったときに決めた、突っ込む向き（決まるまでは null）
    /// </summary>
    private Vector2? _heading;

    /// <param name="burstDuration">弾け飛ぶ時間（秒）</param>
    /// <param name="burstSpeed">弾け飛ぶ速さ（px/フレーム。だんだん遅くなる）</param>
    public ScatterMovementStrategy(float burstDuration = 0.5f, float burstSpeed = 5f)
    {
        _burstDuration = burstDuration;
        _burstSpeed = burstSpeed;
    }

    public void SetFormation(int index, int count, Vector2 shipCenter) =>
        _outward = Vector2.FromAngle(index * Mathf.Tau / Mathf.Max(1, count));

    public void Initialize(Vector2 targetPosition)
    {
        _target = targetPosition;
        _heading = null;
    }

    public Vector2 CalculateMovement(Vector2 currentPosition, Vector2 direction, float speed, float elapsedTime)
    {
        if (elapsedTime < _burstDuration)
        {
            return _outward * _burstSpeed * (1f - (elapsedTime / _burstDuration));
        }
        _heading ??= currentPosition.DirectionTo(_target);
        return _heading.Value * speed;
    }

    public void Reset() => _heading = null;
}
