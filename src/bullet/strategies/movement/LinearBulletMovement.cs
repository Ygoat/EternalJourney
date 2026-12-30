namespace EternalJourney.Bullet.Strategies.Movement;

using Godot;

/// <summary>
/// 直線移動戦略。撃った直後の速さを変えて、加速する弾（ロケット）や、減速して止まる弾（機雷）にもなる
/// </summary>
/// <param name="startSpeedRate">撃った直後の速さの割合</param>
/// <param name="endSpeedRate">速さが変わりきった後の割合</param>
/// <param name="rampTime">速さが変わりきるまでの時間（秒。0 なら最初から一定）</param>
public class LinearBulletMovement(float startSpeedRate = 1f, float endSpeedRate = 1f, float rampTime = 0f) : IBulletMovementStrategy
{
    /// <inheritdoc/>
    public bool NeedsTarget => false;

    /// <inheritdoc/>
    public BulletStep Move(in BulletMotion motion)
    {
        Vector2 direction = motion.Direction.Normalized();
        return new BulletStep(direction * motion.Speed * SpeedRate(motion.ElapsedTime), direction);
    }

    private float SpeedRate(float elapsed) =>
        rampTime <= 0f ? endSpeedRate : Mathf.Lerp(startSpeedRate, endSpeedRate, Mathf.Clamp(elapsed / rampTime, 0f, 1f));
}
