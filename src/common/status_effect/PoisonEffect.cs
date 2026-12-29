namespace EternalJourney.Common.StatusEffect;

/// <summary>
/// 毒：一定の間隔でダメージを受け続ける
/// </summary>
public partial class PoisonEffect : TimedStatusEffect
{
    /// <summary>
    /// 既定の効果時間（秒）
    /// </summary>
    public const float DEFAULT_DURATION = 10f;

    /// <summary>
    /// ダメージを受ける間隔（秒）
    /// </summary>
    public const float DAMAGE_INTERVAL = 1f;

    public PoisonEffect() : base(DEFAULT_DURATION, DAMAGE_INTERVAL) { }
}
