namespace EternalJourney.Cores.Models.Skill;

using EternalJourney.Cores.Models.Research;

/// <summary>
/// スキル・SPスキルの効果の系統（アイコンと衝撃波の色分けに使う）
/// </summary>
public enum EffectTone
{
    /// <summary>色を付けない</summary>
    None,

    /// <summary>攻撃力・会心・ボス特効</summary>
    Attack,

    /// <summary>発射速度・装填</summary>
    Rapid,

    /// <summary>弾の数・大きさ・速さ・貫通</summary>
    Bullet,

    /// <summary>レーザーと放射</summary>
    Beam,

    /// <summary>爆発</summary>
    Blast,

    /// <summary>腐食などの状態異常</summary>
    Poison,

    /// <summary>停止</summary>
    Freeze,

    /// <summary>感電</summary>
    Spark,

    /// <summary>混乱と弱体化</summary>
    Disrupt,

    /// <summary>防御・回避・無敵</summary>
    Guard,

    /// <summary>回復</summary>
    Repair,

    /// <summary>スクラップ・SP・スキルの待ち時間</summary>
    Supply,
}

/// <summary>
/// 効果の系統の決め方と表示名
/// </summary>
public static class EffectTones
{
    /// <summary>
    /// 系統の表示名（アイコンと同じ色のタグに出す）
    /// </summary>
    public static string NameOf(EffectTone tone) => tone switch
    {
        EffectTone.Attack => "攻撃",
        EffectTone.Rapid => "連射",
        EffectTone.Bullet => "弾",
        EffectTone.Beam => "光線",
        EffectTone.Blast => "爆発",
        EffectTone.Poison => "異常",
        EffectTone.Freeze => "停止",
        EffectTone.Spark => "感電",
        EffectTone.Disrupt => "妨害",
        EffectTone.Guard => "防御",
        EffectTone.Repair => "回復",
        EffectTone.Supply => "補給",
        _ => "",
    };

    /// <summary>
    /// 時間で切れる効果の系統。複数の効果を持つものは、その特徴になる方（上にあるもの）で決める
    /// </summary>
    public static EffectTone Of(BattleBuff buff) => buff switch
    {
        { Bonus.Evolutions: EvolutionCatalog.EVERYTHING } => EffectTone.Attack,
        { Regen: > 0f } or { Bonus.RepairDropRate: > 0f } => EffectTone.Repair,
        { Barrier: > 0 } or { ShipDef: > 0f } or { Bonus.DodgeRate: > 0f } => EffectTone.Guard,
        { EnemyAtkCut: > 0f } or { EnemyFireDelay: > 0f } => EffectTone.Disrupt,
        { Bonus.StatusPowerRate: > 0f } => EffectTone.Poison,
        { Bonus.ReachRate: > 0f } or { Bonus.Evolutions: Evolution.BranchBeam | Evolution.RingSpray } => EffectTone.Beam,
        { BulletSpeed: > 0f } or { ArmorPierce: > 0f } or { Bonus.ExtraShots: > 0 } or { Bonus.BulletSizeRate: > 0f }
            or { Bonus.Evolutions: Evolution.OmniShot | Evolution.SplitBlast } => EffectTone.Bullet,
        { Bonus.BlastRadiusRate: > 0f } or { Bonus.ChainBlastRate: > 0f } => EffectTone.Blast,
        { FireRate: > 0f } or { Bonus.LockTimeReduction: > 0f } => EffectTone.Rapid,
        { Bonus.ScrapGainRate: > 0f } or { Bonus.CooldownReduction: > 0f } => EffectTone.Supply,
        _ => EffectTone.Attack,
    };
}
