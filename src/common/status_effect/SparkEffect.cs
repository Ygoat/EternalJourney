namespace EternalJourney.Common.StatusEffect;

/// <summary>
/// 感電：移動速度と射撃速度が落ちる
/// </summary>
public partial class SparkEffect : TimedStatusEffect
{
    /// <summary>
    /// 既定の効果時間（秒）
    /// </summary>
    public const float DEFAULT_DURATION = 8f;

    /// <summary>
    /// 感電中の移動速度の倍率
    /// </summary>
    public const float MOVE_SPEED_MULTIPLIER = 0.45f;

    /// <summary>
    /// 感電中の射撃間隔の倍率
    /// </summary>
    public const float FIRE_INTERVAL_MULTIPLIER = 2.2f;

    public SparkEffect() : base(DEFAULT_DURATION) { }
}
