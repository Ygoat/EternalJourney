namespace EternalJourney.Common.StatusEffect;

/// <summary>
/// スタン：動きが止まる
/// </summary>
public partial class StunEffect : TimedStatusEffect
{
    /// <summary>
    /// 既定の効果時間（秒）
    /// </summary>
    public const float DEFAULT_DURATION = 2f;

    public StunEffect() : base(DEFAULT_DURATION) { }
}
