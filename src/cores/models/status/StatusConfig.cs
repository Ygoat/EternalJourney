namespace EternalJourney.Cores.Models.Status;

using System.Collections.Generic;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 状態異常の設定値（data/masters/StatusConfig.json）。値の意味は docs/状態異常仕様.md の章を参照
/// </summary>
public sealed record StatusConfig
{
    /// <summary>ゲージと Lv（4章）</summary>
    public required StatusGaugeConfig Gauge { get; init; }

    /// <summary>単体の効果（5章）</summary>
    public required StatusEffectConfig Effects { get; init; }

    /// <summary>掌握（7章）</summary>
    public required StatusControlConfig Control { get; init; }

    /// <summary>伝染（7.3）</summary>
    public required StatusInfectionConfig Infection { get; init; }

    /// <summary>反応（6章）</summary>
    public required StatusReactionConfig Reactions { get; init; }

    /// <summary>通常の敵とボスの差（10章）</summary>
    public required StatusProfiles Profiles { get; init; }

    /// <summary>属性を持つ武器の、蓄積量と状態異常威力（属性そのものは WeaponCatalog で決める）</summary>
    public required IReadOnlyDictionary<WeaponType, StatusWeaponConfig> Weapons { get; init; }

    /// <summary>武器枠を持たない攻撃（SPスキル）が与える状態異常</summary>
    public required StatusSpecialConfig Special { get; init; }

    /// <summary>スキルの「増幅」で、属性のない武器が与える掌握</summary>
    public required StatusAmplifyConfig Amplify { get; init; }

    /// <summary>スキルの「拡散」</summary>
    public required StatusScatterConfig Scatter { get; init; }

    /// <summary>敵の種類ごとの、蓄積量の倍率</summary>
    public required StatusGainScales GainScales { get; init; }
}

/// <summary>
/// 武器の状態異常の設定
/// </summary>
/// <param name="Gain">1回の命中で溜まる量</param>
/// <param name="Power">状態異常威力</param>
public sealed record StatusWeaponConfig(float Gain, float Power);

/// <summary>
/// 武器枠を持たない攻撃（SPスキル）の設定
/// </summary>
/// <param name="Power">状態異常威力</param>
public sealed record StatusSpecialConfig(float Power);

/// <summary>
/// スキルの「増幅」の設定
/// </summary>
/// <param name="ControlGainPerSecond">属性のない武器が、当て続けたときに毎秒溜める掌握の量</param>
/// <param name="ControlPower">その状態異常威力</param>
public sealed record StatusAmplifyConfig(float ControlGainPerSecond, float ControlPower);

/// <summary>
/// スキルの「拡散」の設定
/// </summary>
/// <param name="Radius">届く範囲の半径（px）</param>
/// <param name="MaxTargets">届く敵の数</param>
public sealed record StatusScatterConfig(float Radius, int MaxTargets);

/// <summary>
/// 敵の種類ごとの、蓄積量の倍率
/// </summary>
/// <param name="Default">一覧にない雑魚</param>
/// <param name="Boss">ボス</param>
/// <param name="Kinds">個別に決める雑魚</param>
public sealed record StatusGainScales(float Default, float Boss, IReadOnlyDictionary<EnemyKind, float> Kinds)
{
    /// <summary>
    /// 敵の倍率
    /// </summary>
    /// <param name="species">雑魚の種類（ボスは null）</param>
    public float Of(EnemyKind? species) => species is EnemyKind kind ? Kinds.GetValueOrDefault(kind, Default) : Boss;
}

/// <summary>
/// ゲージの減り方
/// </summary>
/// <param name="Delay">最後に蓄積してから、減り始めるまでの秒数</param>
/// <param name="PerSecond">毎秒の減少量</param>
public sealed record StatusDecayConfig(float Delay, float PerSecond);

/// <summary>
/// ゲージと Lv の設定
/// </summary>
public sealed record StatusGaugeConfig
{
    public required float Lv2Threshold { get; init; }
    public required float Lv3Threshold { get; init; }

    /// <summary>Lv3 になるたびに、必要量に掛かる倍率</summary>
    public required float Lv3GrowthRate { get; init; }

    /// <summary>「Lv1 に戻す」ときの値</summary>
    public required float ResetValue { get; init; }

    /// <summary>命中したときに保証する最低の値</summary>
    public required float MinValueOnHit { get; init; }

    /// <summary>1発だけの命中でも Lv1 を続ける秒数</summary>
    public required float MinLv1Duration { get; init; }

    public required IReadOnlyDictionary<StatusElement, StatusDecayConfig> Decay { get; init; }

    /// <summary>感電の命中数を数える秒数</summary>
    public required float ShockHitWindow { get; init; }
    public required float ShockBonusPerHit { get; init; }
    public required float ShockMaxMultiplier { get; init; }

    /// <summary>破甲の補正の基準になる、弾の基礎威力</summary>
    public required float ArmorBreakReferenceDamage { get; init; }
    public required float ArmorBreakMinMultiplier { get; init; }
    public required float ArmorBreakMaxMultiplier { get; init; }

    /// <summary>掌握の補正: ほかの属性（Lv2 以上）1種類ごとの上乗せ</summary>
    public required float ControlBonusPerElement { get; init; }
    public required float ControlMaxMultiplier { get; init; }
}

/// <summary>
/// 単体の効果の設定（Lv ごとの値は Lv1 から順に並ぶ）
/// </summary>
public sealed record StatusEffectConfig
{
    /// <summary>腐食・燃焼のダメージ倍率</summary>
    public required IReadOnlyList<float> DamageMultiplierByLevel { get; init; }

    /// <summary>腐食・燃焼を重ねたときの重み（寄与の大きい順）</summary>
    public required IReadOnlyList<float> DamageStackWeights { get; init; }

    public required IReadOnlyList<float> FreezeByLevel { get; init; }
    public required IReadOnlyList<float> ShockByLevel { get; init; }
    public required IReadOnlyList<float> ArmorBreakByLevel { get; init; }

    /// <summary>凍結・感電・破甲を重ねたとき、残りの武器枠が足す割合</summary>
    public required IReadOnlyList<float> PercentStackBonusByLevel { get; init; }

    /// <summary>腐食のダメージ間隔（秒）</summary>
    public required float CorrosionTickInterval { get; init; }

    /// <summary>射撃しない敵が、射撃1回とみなされるまでの移動時間（秒）</summary>
    public required float BurnMoveInterval { get; init; }
}

/// <summary>
/// 掌握の設定
/// </summary>
public sealed record StatusControlConfig
{
    public required float AimErrorDegrees { get; init; }
    public required float MisfireChance { get; init; }

    /// <summary>混乱の長さ（秒）</summary>
    public required float Duration { get; init; }

    /// <summary>混乱中にほかの武器枠が Lv3 になったときの延長（秒）</summary>
    public required float Extension { get; init; }
    public required float Cooldown { get; init; }
    public required int MaxExtensions { get; init; }
    public required int MaxControlledEnemies { get; init; }

    /// <summary>混乱中の敵に、プレイヤーが与えるダメージの倍率</summary>
    public required float PlayerDamageMultiplier { get; init; }

    /// <summary>混乱中の敵に狙う相手がいないときの、プレイヤーが与えるダメージの倍率</summary>
    public required float NoTargetDamageMultiplier { get; init; }
}

/// <summary>
/// 伝染の設定
/// </summary>
/// <param name="BulletValue">誤射・混乱中の弾がうつすゲージの値</param>
/// <param name="DeathValue">混乱中に撃破したときにうつすゲージの値</param>
/// <param name="DeathRadius">混乱中に撃破したときに届く半径</param>
public sealed record StatusInfectionConfig(float BulletValue, float DeathValue, float DeathRadius);

/// <summary>
/// 熱衝撃の設定
/// </summary>
/// <param name="Power">状態異常威力に掛ける倍率</param>
public sealed record StatusPowerReaction(float Power);

/// <summary>
/// 範囲ダメージの反応の設定
/// </summary>
public sealed record StatusAreaReaction(float Power, float EnhancedPower, float Radius)
{
    public float PowerOf(bool enhanced) => enhanced ? EnhancedPower : Power;
}

/// <summary>
/// 倍率の反応の設定
/// </summary>
public sealed record StatusMultiplierReaction(float Multiplier, float EnhancedMultiplier)
{
    public float MultiplierOf(bool enhanced) => enhanced ? EnhancedMultiplier : Multiplier;
}

/// <summary>
/// 粉砕の設定
/// </summary>
/// <param name="Expire">次の一撃を待つ秒数</param>
public sealed record StatusShatterReaction(float Multiplier, float Expire);

/// <summary>
/// 停止の設定
/// </summary>
/// <param name="Duration">止まる秒数</param>
/// <param name="DamageTaken">止まっている間に受けるダメージの倍率</param>
public sealed record StatusHaltReaction(float Duration, float DamageTaken);

/// <summary>
/// 電解の設定（腐食のダメージ間隔を割る数）
/// </summary>
public sealed record StatusElectrolysisReaction(float IntervalDivisor, float EnhancedIntervalDivisor)
{
    public float DivisorOf(bool enhanced) => enhanced ? EnhancedIntervalDivisor : IntervalDivisor;
}

/// <summary>
/// 崩壊の設定
/// </summary>
/// <param name="Distance">1回のダメージを受けるまでに動く距離（px）</param>
public sealed record StatusCollapseReaction(float Distance);

/// <summary>
/// 掛け合わせが与える、敵の最大 HP に対する割合のダメージ（防御を無視する）
/// </summary>
/// <param name="Rate">1回の割合</param>
/// <param name="EnhancedRate">両方が Lv3 のときの割合</param>
public sealed record StatusHpDamage(float Rate, float EnhancedRate)
{
    public float RateOf(bool enhanced) => enhanced ? EnhancedRate : Rate;
}

/// <summary>
/// 漏電の設定
/// </summary>
/// <param name="MaxTargets">放電が届く敵の数</param>
/// <param name="Interval">放電の間隔（秒）</param>
public sealed record StatusLeakageReaction(float Radius, int MaxTargets, float Interval);

/// <summary>
/// 反応の設定
/// </summary>
public sealed record StatusReactionConfig
{
    public required StatusPowerReaction ThermalShock { get; init; }
    public required StatusAreaReaction Deflagration { get; init; }
    public required StatusShatterReaction Shatter { get; init; }
    public required StatusHaltReaction Halt { get; init; }
    public required StatusMultiplierReaction Misfire { get; init; }
    public required StatusMultiplierReaction Spreadfire { get; init; }
    public required StatusMultiplierReaction Permeation { get; init; }
    public required StatusElectrolysisReaction Electrolysis { get; init; }
    public required StatusCollapseReaction Collapse { get; init; }
    public required StatusLeakageReaction Leakage { get; init; }

    /// <summary>
    /// 最大 HP に対する割合のダメージ。起きる時機は反応ごとに違う（熱衝撃・爆燃=起爆したとき、粉砕=次の破甲の弾、
    /// 暴発・延焼=敵が撃つたび、浸透・電解=腐食のダメージのたび、崩壊=動くたび、漏電=放電が当たるたび。停止にはない）
    /// </summary>
    public required IReadOnlyDictionary<StatusReaction, StatusHpDamage> HpDamage { get; init; }
}

/// <summary>
/// 通常の敵とボスの設定
/// </summary>
/// <param name="Normal">通常の敵</param>
/// <param name="Boss">ボス</param>
public sealed record StatusProfiles(StatusProfile Normal, StatusProfile Boss);

/// <summary>
/// 敵の区分ごとの設定
/// </summary>
public sealed record StatusProfile
{
    public required float Lv3Duration { get; init; }

    /// <summary>SPスキルで強制した Lv3 の長さ（秒）</summary>
    public required float ForcedLv3Duration { get; init; }

    /// <summary>SPスキルの「支配」の長さ（秒）</summary>
    public required float DominateDuration { get; init; }

    /// <summary>Lv3 に必要な量の上限（null なら上限なし）</summary>
    public required float? Lv3ThresholdMax { get; init; }

    /// <summary>Lv1 に戻した後、蓄積量が半分になる秒数</summary>
    public required float HalfGainDuration { get; init; }
    public required float SameReactionInterval { get; init; }
    public required float DetonationInterval { get; init; }
    public required float SustainStartInterval { get; init; }

    /// <summary>継続型が続く長さの上限（null なら上限なし）</summary>
    public required float? SustainMaxDuration { get; init; }

    /// <summary>継続型が終わってから、再開できるまでの秒数</summary>
    public required float SustainRest { get; init; }
    public required float HaltInterval { get; init; }

    /// <summary>停止で移動も止まるか（false なら射撃だけ止まる）</summary>
    public required bool HaltStopsMovement { get; init; }

    /// <summary>最大 HP に対する割合のダメージに掛かる倍率</summary>
    public required float HpDamageScale { get; init; }

    /// <summary>掌握のゲージの上限（null なら上限なし。ボスは Lv3 に届かせない）</summary>
    public required float? ControlValueMax { get; init; }
}
