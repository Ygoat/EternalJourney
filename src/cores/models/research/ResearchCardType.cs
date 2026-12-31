namespace EternalJourney.Cores.Models.Research;

using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 研究カードの種類
/// </summary>
public enum ResearchCardType
{
    /// <summary>攻撃力増強（Weapon）</summary>
    AtkUp,
    /// <summary>連射強化（Weapon）</summary>
    FireRateUp,
    /// <summary>多連射（Weapon）</summary>
    MultiShot,
    /// <summary>貫通強化（Weapon）</summary>
    PierceUp,
    /// <summary>射程延長（Weapon）</summary>
    ReachUp,
    /// <summary>装甲強化（Ship）</summary>
    ShipDefUp,
    /// <summary>船体拡張（Ship）</summary>
    ShipMaxHpUp,
    /// <summary>冷却短縮（Skill）</summary>
    CooldownDown,
    /// <summary>効果延長（Skill）</summary>
    BuffDurationUp,
    /// <summary>回復強化（Skill）</summary>
    HealUp,
    /// <summary>SP効率（SP）</summary>
    SpGainUp,
    /// <summary>SP威力（SP）</summary>
    SpDamageUp,

    /// <summary>
    /// 弾丸サイズアップ
    /// </summary>
    BulletSizeUp,

    /// <summary>
    /// リロード高速化（リロード・オーバーヒート等で撃てない時間の短縮）
    /// </summary>
    ReloadUp,

    /// <summary>
    /// スクラップ収集範囲の拡大
    /// </summary>
    ScrapRangeUp,

    /// <summary>会心率（ときどき威力が2倍になる）</summary>
    CritUp,

    /// <summary>状態異常と掛け合わせのダメージ</summary>
    PoisonUp,

    /// <summary>状態異常の溜まりやすさ</summary>
    StatusDurationUp,

    /// <summary>自分の爆発の範囲</summary>
    BlastRadiusUp,

    /// <summary>倒した敵の爆発の威力</summary>
    ChainBlastUp,

    /// <summary>ボスへのダメージ</summary>
    BossDamageUp,

    /// <summary>敵を倒したときの回復</summary>
    KillHealUp,

    /// <summary>集めるスクラップの量</summary>
    ScrapGainUp,

    /// <summary>船のHPが半分以下のときのダメージ</summary>
    LastStand,

    /// <summary>
    /// 追加砲塔（武器は引いたときに決まる。銃座に積んでいない武器も、解放していない武器も出る）
    /// </summary>
    ExtraTurret,

    /// <summary>
    /// 護衛機（船のまわりを飛び、近づく敵を撃つ）
    /// </summary>
    Escort,

    /// <summary>
    /// 刃輪（回転する刃の輪が、触れた敵を削る）
    /// </summary>
    BladeRing,

    /// <summary>
    /// 成長弾（弾が飛ぶほど大きく、強くなる）
    /// </summary>
    GrowingShot,

    /// <summary>
    /// 分身弾（命中するたびに、同じ弾が別の方向へ生まれる）
    /// </summary>
    CloneShot,

    /// <summary>進化: 全方位射撃（弾）</summary>
    OmniShot,

    /// <summary>進化: 分裂爆発（爆発弾）</summary>
    SplitBlast,

    /// <summary>進化: 分岐レーザー（レーザー）</summary>
    BranchBeam,

    /// <summary>進化: 全周放射（火炎・冷気）</summary>
    RingSpray,

    /// <summary>進化: 連鎖電撃（弾）</summary>
    ChainLightning,

    /// <summary>進化: 腐食の連鎖（腐食の武器）</summary>
    Plague,
}

/// <summary>
/// 研究カードが強化する対象
/// </summary>
public enum ResearchTarget
{
    Ship,
    Weapon,
    Skill,
    SP,
}

/// <summary>
/// 研究カード（抽選結果の1枚）
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Rarity">レアリティ</param>
/// <param name="Weapon">追加砲塔の武器（ほかのカードは null）</param>
public readonly record struct ResearchCard(ResearchCardType Type, ResearchRarity Rarity, WeaponType? Weapon = null);

/// <summary>
/// 取得済みカード（同じ種類・レアリティは累積する）
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Rarity">レアリティ</param>
/// <param name="Count">取得回数</param>
/// <param name="Weapon">追加砲塔の武器（ほかのカードは null）</param>
public readonly record struct AcquiredCard(ResearchCardType Type, ResearchRarity Rarity, int Count, WeaponType? Weapon = null);
