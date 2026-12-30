namespace EternalJourney.Bullet.Strategies.Movement;

using Godot;

/// <summary>
/// 蛇行移動戦略（左右に振れながら前へ進み、幅のある範囲をなぎ払う）
/// </summary>
/// <param name="amplitude">左右に振れる幅（px）</param>
/// <param name="period">1往復の時間（秒）</param>
public class WaveBulletMovement(float amplitude, float period) : IBulletMovementStrategy
{
    /// <inheritdoc/>
    public bool NeedsTarget => false;

    /// <inheritdoc/>
    public BulletStep Move(in BulletMotion motion)
    {
        // 進む向きは変えず、横へのずれだけを足す（向きごと変えると、真っすぐ進まなくなる）
        Vector2 direction = motion.Direction.Normalized();
        float side = Offset(motion.ElapsedTime) - Offset(motion.ElapsedTime - motion.Delta);
        return new BulletStep(direction * motion.Speed + direction.Orthogonal() * side, direction);
    }

    private float Offset(float time) => amplitude * Mathf.Sin(Mathf.Tau * Mathf.Max(0f, time) / period);
}
