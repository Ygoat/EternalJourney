namespace EternalJourney.Common.StatusEffect;

/// <summary>
/// ハッキング：敵の武器が味方（ほかの敵）を狙うようになる
/// </summary>
public partial class HackEffect : TimedStatusEffect
{
    /// <summary>
    /// 既定の効果時間（秒）
    /// </summary>
    public const float DEFAULT_DURATION = 8f;

    public HackEffect() : base(DEFAULT_DURATION) { }
}
