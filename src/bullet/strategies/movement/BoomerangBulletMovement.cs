namespace EternalJourney.Bullet.Strategies.Movement;

using Godot;

/// <summary>
/// ブーメラン移動戦略（だんだん遅くなって折り返し、撃った場所へ戻る。行きと帰りの2回当たる）
/// </summary>
/// <param name="turnTime">折り返すまでの時間（秒）</param>
public class BoomerangBulletMovement(float turnTime) : IBulletMovementStrategy
{
    /// <summary>
    /// 撃った場所にこの距離（px）まで戻ったら飛び終わる
    /// </summary>
    public const float CATCH_DISTANCE = 24f;

    /// <summary>
    /// 帰りの速さの上限（元の速さに対する割合）
    /// </summary>
    private const float MAX_RETURN_RATE = 1.3f;

    /// <inheritdoc/>
    public bool NeedsTarget => false;

    /// <inheritdoc/>
    public BulletStep Move(in BulletMotion motion)
    {
        Vector2 direction = motion.Direction.Normalized();
        float rate = 1f - (motion.ElapsedTime / turnTime);
        if (rate > 0f)
        {
            return new BulletStep(direction * motion.Speed * rate, direction);
        }
        Vector2 back = motion.Position.DirectionTo(motion.Origin);
        float step = motion.Speed * Mathf.Min(MAX_RETURN_RATE, -rate);
        bool caught = motion.Position.DistanceTo(motion.Origin) <= Mathf.Max(CATCH_DISTANCE, step);
        // 向きは撃ったときのまま（帰りの向きにすると、折り返しで絵が急に回る）
        return new BulletStep(back * step, direction, caught);
    }
}
