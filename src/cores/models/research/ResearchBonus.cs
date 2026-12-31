namespace EternalJourney.Cores.Models.Research;

using System;

/// <summary>
/// 研究による累計強化値（バトル中ずっと有効）。不変の値で、カードを適用すると新しい値を返す
/// </summary>
public readonly record struct ResearchBonus
{
    /// <summary>
    /// 間隔・クールダウン短縮の下限（元の値に対する倍率）
    /// </summary>
    public const float MIN_INTERVAL_MULTIPLIER = 0.4f;

    /// <summary>
    /// 攻撃をかわす確率の上限
    /// </summary>
    public const float MAX_DODGE = 0.6f;

    /// <summary>
    /// 分身の弾の威力の上限（元の弾に対する割合）
    /// </summary>
    public const float MAX_CLONE_RATE = 0.8f;

    /// <summary>全ダメージ増加率（0.1 = +10%）</summary>
    public float AtkRate { get; init; }

    /// <summary>射撃・照射間隔の短縮率（累計）</summary>
    public float FireIntervalReduction { get; init; }

    /// <summary>「多連射」を取った枚数（射線の数は ShotLines が決める）</summary>
    public int LineCards { get; init; }

    /// <summary>増えた射線の威力（本線に対する割合。取った中で一番高いもの）</summary>
    public float LineSideRate { get; init; }

    /// <summary>本数を増やせなくなったときに上がる威力の合計</summary>
    public float LinePower { get; init; }

    /// <summary>弾の追加貫通数</summary>
    public int PierceBonus { get; init; }

    /// <summary>レーザー・放射の射程増加率</summary>
    public float ReachRate { get; init; }

    /// <summary>船の防御加算値</summary>
    public float ShipDef { get; init; }

    /// <summary>船の最大HP加算値</summary>
    public float ShipMaxHp { get; init; }

    /// <summary>スキルのクールダウン短縮率（累計）</summary>
    public float CooldownReduction { get; init; }

    /// <summary>バフの持続時間加算（秒）</summary>
    public float BuffDuration { get; init; }

    /// <summary>スキルの回復量増加率</summary>
    public float HealRate { get; init; }

    /// <summary>SP獲得量増加率</summary>
    public float SpGainRate { get; init; }

    /// <summary>SPスキルのダメージ増加率</summary>
    public float SpDamageRate { get; init; }

    /// <summary>
    /// 弾のサイズの増加率（0.3 で +30%）
    /// </summary>
    public float BulletSizeRate { get; init; }

    /// <summary>
    /// 撃てない時間（リロード・オーバーヒート等）の短縮率
    /// </summary>
    public float LockTimeReduction { get; init; }

    /// <summary>
    /// スクラップ収集範囲の増加率
    /// </summary>
    public float ScrapRangeRate { get; init; }

    /// <summary>会心（威力2倍）の確率</summary>
    public float CritRate { get; init; }

    /// <summary>状態異常と掛け合わせのダメージの増加率</summary>
    public float StatusPowerRate { get; init; }

    /// <summary>状態異常の溜まりやすさの増加率</summary>
    public float StatusGainRate { get; init; }

    /// <summary>自分の爆発の範囲の増加率</summary>
    public float BlastRadiusRate { get; init; }

    /// <summary>倒した敵の爆発の威力の増加率</summary>
    public float ChainBlastRate { get; init; }

    /// <summary>ボスへのダメージの増加率</summary>
    public float BossDamageRate { get; init; }

    /// <summary>リペアコアが出る確率の加算値</summary>
    public float RepairDropRate { get; init; }

    /// <summary>集めるスクラップの増加率</summary>
    public float ScrapGainRate { get; init; }

    /// <summary>船のHPが半分以下のときのダメージ増加率</summary>
    public float LastStandRate { get; init; }

    /// <summary>敵の攻撃をかわす確率</summary>
    public float DodgeRate { get; init; }

    /// <summary>護衛機のカードの枚数</summary>
    public int EscortCards { get; init; }

    /// <summary>護衛機のカードの威力の合計（実際の数と威力は EscortSquad が決める）</summary>
    public float EscortAtk { get; init; }

    /// <summary>護衛機のカードのうち、一番強いものの威力</summary>
    public float EscortBest { get; init; }

    /// <summary>刃輪が1回に削る威力（0 なら、ない）</summary>
    public float BladeAtk { get; init; }

    /// <summary>弾が飛びきったときの、威力の増加率（大きさも一緒に育つ）</summary>
    public float ShotGrowthRate { get; init; }

    /// <summary>命中で生まれる分身の弾の、元の弾に対する威力（0 なら生まれない）</summary>
    public float ShotCloneRate { get; init; }

    /// <summary>
    /// 進化ごとの段階
    /// </summary>
    public EvolutionStages Evolutions { get; init; }

    /// <summary>
    /// 進化の今の段階の強さ（まだ進化していなければ、数も威力も 0）
    /// </summary>
    public EvolutionStep StepOf(Evolution evolution) => EvolutionCatalog.StepOf(evolution, Evolutions.Of(evolution));

    /// <summary>
    /// 弾のサイズの倍率
    /// </summary>
    public float BulletSizeMultiplier => 1f + BulletSizeRate;

    /// <summary>
    /// 撃てない時間の倍率（下限あり）
    /// </summary>
    public float LockTimeMultiplier => Math.Max(MIN_INTERVAL_MULTIPLIER, 1f - LockTimeReduction);

    /// <summary>
    /// スクラップ収集範囲の倍率
    /// </summary>
    public float ScrapRangeMultiplier => 1f + ScrapRangeRate;

    /// <summary>
    /// 射撃・照射間隔に掛ける倍率（下限あり）
    /// </summary>
    public float FireIntervalMultiplier => Math.Max(MIN_INTERVAL_MULTIPLIER, 1f - FireIntervalReduction);

    /// <summary>
    /// スキルのクールダウンに掛ける倍率（下限あり）
    /// </summary>
    public float CooldownMultiplier => Math.Max(MIN_INTERVAL_MULTIPLIER, 1f - CooldownReduction);

    /// <summary>
    /// 射程に掛ける倍率
    /// </summary>
    public float ReachMultiplier => 1f + ReachRate;

    /// <summary>
    /// 攻撃をかわす確率（上限あり）
    /// </summary>
    public float DodgeChance => Math.Min(MAX_DODGE, DodgeRate);

    /// <summary>
    /// 自分の爆発の範囲の倍率
    /// </summary>
    public float BlastRadiusMultiplier => 1f + BlastRadiusRate;

    /// <summary>
    /// 2つの強化値を足す
    /// </summary>
    public static ResearchBonus operator +(ResearchBonus a, ResearchBonus b) => new()
    {
        AtkRate = a.AtkRate + b.AtkRate,
        FireIntervalReduction = a.FireIntervalReduction + b.FireIntervalReduction,
        LineCards = a.LineCards + b.LineCards,
        LineSideRate = Math.Max(a.LineSideRate, b.LineSideRate),
        LinePower = a.LinePower + b.LinePower,
        PierceBonus = a.PierceBonus + b.PierceBonus,
        ReachRate = a.ReachRate + b.ReachRate,
        ShipDef = a.ShipDef + b.ShipDef,
        ShipMaxHp = a.ShipMaxHp + b.ShipMaxHp,
        CooldownReduction = a.CooldownReduction + b.CooldownReduction,
        BuffDuration = a.BuffDuration + b.BuffDuration,
        HealRate = a.HealRate + b.HealRate,
        SpGainRate = a.SpGainRate + b.SpGainRate,
        SpDamageRate = a.SpDamageRate + b.SpDamageRate,
        BulletSizeRate = a.BulletSizeRate + b.BulletSizeRate,
        LockTimeReduction = a.LockTimeReduction + b.LockTimeReduction,
        ScrapRangeRate = a.ScrapRangeRate + b.ScrapRangeRate,
        CritRate = a.CritRate + b.CritRate,
        StatusPowerRate = a.StatusPowerRate + b.StatusPowerRate,
        StatusGainRate = a.StatusGainRate + b.StatusGainRate,
        BlastRadiusRate = a.BlastRadiusRate + b.BlastRadiusRate,
        ChainBlastRate = a.ChainBlastRate + b.ChainBlastRate,
        BossDamageRate = a.BossDamageRate + b.BossDamageRate,
        RepairDropRate = a.RepairDropRate + b.RepairDropRate,
        ScrapGainRate = a.ScrapGainRate + b.ScrapGainRate,
        LastStandRate = a.LastStandRate + b.LastStandRate,
        DodgeRate = a.DodgeRate + b.DodgeRate,
        EscortCards = a.EscortCards + b.EscortCards,
        EscortAtk = a.EscortAtk + b.EscortAtk,
        EscortBest = Math.Max(a.EscortBest, b.EscortBest),
        BladeAtk = a.BladeAtk + b.BladeAtk,
        ShotGrowthRate = a.ShotGrowthRate + b.ShotGrowthRate,
        ShotCloneRate = Math.Min(MAX_CLONE_RATE, a.ShotCloneRate + b.ShotCloneRate),
        Evolutions = EvolutionStages.Max(a.Evolutions, b.Evolutions),
    };

    /// <summary>
    /// カードの効果を加えた新しい値を返す
    /// </summary>
    public ResearchBonus Apply(ResearchCard card)
    {
        if (EvolutionCatalog.Find(card.Type) is EvolutionDefinition evolution)
        {
            return this with { Evolutions = Evolutions.Up(evolution.Effect) };
        }
        float v = ResearchCardCatalog.Get(card.Type).ValueOf(card.Rarity);
        float pct = v / 100f;
        return card.Type switch
        {
            ResearchCardType.AtkUp => this with { AtkRate = AtkRate + pct },
            ResearchCardType.FireRateUp => this with { FireIntervalReduction = FireIntervalReduction + pct },
            ResearchCardType.MultiShot => this with
            {
                LineCards = LineCards + 1,
                LineSideRate = Math.Max(LineSideRate, pct),
                LinePower = LinePower + ShotLines.PowerOf(card.Rarity),
            },
            ResearchCardType.PierceUp => this with { PierceBonus = PierceBonus + (int)v },
            ResearchCardType.ReachUp => this with { ReachRate = ReachRate + pct },
            ResearchCardType.ShipDefUp => this with { ShipDef = ShipDef + v },
            ResearchCardType.ShipMaxHpUp => this with { ShipMaxHp = ShipMaxHp + v },
            ResearchCardType.CooldownDown => this with { CooldownReduction = CooldownReduction + pct },
            ResearchCardType.BuffDurationUp => this with { BuffDuration = BuffDuration + v },
            ResearchCardType.HealUp => this with { HealRate = HealRate + pct },
            ResearchCardType.SpGainUp => this with { SpGainRate = SpGainRate + pct },
            ResearchCardType.SpDamageUp => this with { SpDamageRate = SpDamageRate + pct },
            ResearchCardType.BulletSizeUp => this with { BulletSizeRate = BulletSizeRate + pct },
            ResearchCardType.ReloadUp => this with { LockTimeReduction = LockTimeReduction + pct },
            ResearchCardType.ScrapRangeUp => this with { ScrapRangeRate = ScrapRangeRate + pct },
            ResearchCardType.CritUp => this with { CritRate = CritRate + pct },
            ResearchCardType.PoisonUp => this with { StatusPowerRate = StatusPowerRate + pct },
            ResearchCardType.StatusDurationUp => this with { StatusGainRate = StatusGainRate + pct },
            ResearchCardType.BlastRadiusUp => this with { BlastRadiusRate = BlastRadiusRate + pct },
            ResearchCardType.ChainBlastUp => this with { ChainBlastRate = ChainBlastRate + pct },
            ResearchCardType.BossDamageUp => this with { BossDamageRate = BossDamageRate + pct },
            ResearchCardType.KillHealUp => this with { RepairDropRate = RepairDropRate + pct },
            ResearchCardType.ScrapGainUp => this with { ScrapGainRate = ScrapGainRate + pct },
            ResearchCardType.LastStand => this with { LastStandRate = LastStandRate + pct },
            ResearchCardType.Escort => this with
            {
                EscortCards = EscortCards + 1,
                EscortAtk = EscortAtk + v,
                EscortBest = Math.Max(EscortBest, v),
            },
            ResearchCardType.BladeRing => this with { BladeAtk = BladeAtk + v },
            ResearchCardType.GrowingShot => this with { ShotGrowthRate = ShotGrowthRate + pct },
            ResearchCardType.CloneShot => this with { ShotCloneRate = Math.Min(MAX_CLONE_RATE, ShotCloneRate + pct) },
            // 追加砲塔は、カードの武器を WeaponMount が積む
            _ => this,
        };
    }
}
