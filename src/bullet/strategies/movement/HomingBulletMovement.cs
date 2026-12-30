namespace EternalJourney.Bullet.Strategies.Movement;

using Godot;

/// <summary>
/// 追尾移動戦略（近くの敵へ少しずつ向きを変えながら飛ぶ）
/// </summary>
/// <param name="turnDegPerSec">1秒に曲がれる角度（度）</param>
/// <param name="delay">撃ってから曲がり始めるまでの時間（秒）</param>
/// <param name="startSpeedRate">撃った直後の速さの割合（ミサイルは遅く飛び出して加速する）</param>
/// <param name="rampTime">加速しきるまでの時間（秒）</param>
public class HomingBulletMovement(float turnDegPerSec, float delay = 0f, float startSpeedRate = 1f, float rampTime = 0f) : IBulletMovementStrategy
{
    /// <inheritdoc/>
    public bool NeedsTarget => true;

    /// <inheritdoc/>
    public BulletStep Move(in BulletMotion motion)
    {
        Vector2 direction = motion.Direction.Normalized();
        if (motion.Target is Vector2 target && motion.ElapsedTime >= delay)
        {
            float limit = Mathf.DegToRad(turnDegPerSec) * motion.Delta;
            float angle = direction.AngleTo(motion.Position.DirectionTo(target));
            direction = direction.Rotated(Mathf.Clamp(angle, -limit, limit));
        }
        float rate = rampTime <= 0f ? 1f : Mathf.Lerp(startSpeedRate, 1f, Mathf.Clamp(motion.ElapsedTime / rampTime, 0f, 1f));
        return new BulletStep(direction * motion.Speed * rate, direction);
    }
}
