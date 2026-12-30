namespace EternalJourney.Cores.Models.Skill;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// SPスキルの種類（セーブには名前で残すので、名前は変えない）
/// </summary>
public enum SpSkillType
{
    Stun,
    BigDamage,
    AttackDown,
    FireRateDown,

    /// <summary>
    /// 一定時間の無敵バリア
    /// </summary>
    Barrier,

    /// <summary>
    /// ハック（命中した敵が同士討ちする）
    /// </summary>
    Hack,

    /// <summary>
    /// スパーク（命中した敵の移動速度・射撃速度を落とす）
    /// </summary>
    Spark,

    // 攻撃
    TripleWave,
    MeteorRain,
    CarpetBomb,
    BossBreaker,
    VampireWave,
    ScrapStorm,
    CriticalWave,
    SolarFlare,
    ShatterFall,

    // 妨害
    PlagueWave,
    AbsoluteZero,
    ThunderStorm,
    VirusStorm,
    TotalJam,

    // 強化と守り
    FullRepair,
    Fortress,
    Overclock,
    PowerSurge,
    BulletStorm,
    GiantRounds,
    EvolveDrive,
    InfiniteAmmo,
    SkillRefresh,
}

/// <summary>
/// SPスキルの分類（選択画面のタブ）
/// </summary>
public enum SpSkillGroup
{
    Attack,
    Disrupt,
    Boost,
}

/// <summary>
/// 衝撃波の色合い（何が起きたかを色で見分ける）
/// </summary>
public enum SpTone
{
    /// <summary>爆発や炎</summary>
    Fire,

    /// <summary>凍結・スタン</summary>
    Ice,

    /// <summary>毒</summary>
    Poison,

    /// <summary>ハッキングと弱体化</summary>
    Hack,

    /// <summary>感電</summary>
    Spark,

    /// <summary>吸収</summary>
    Blood,

    /// <summary>味方の強化と守り</summary>
    Power,
}

/// <summary>
/// 衝撃波（船から広がり、触れた敵に1回ずつ当たる）
/// </summary>
/// <param name="Damage">ダメージ</param>
/// <param name="Waves">続けて出す数</param>
/// <param name="BossMultiplier">ボスへのダメージの倍率</param>
/// <param name="LeechPerHit">当たった敵1体ごとの、船の回復量</param>
/// <param name="Stun">スタンさせるか</param>
/// <param name="Poison">毒を与えるか</param>
/// <param name="Hack">ハッキングするか</param>
/// <param name="Spark">感電させるか</param>
/// <param name="StatusDuration">状態異常の持続時間（秒。0 なら既定）</param>
public sealed record SpBurst(
    float Damage,
    int Waves = 1,
    float BossMultiplier = 1f,
    float LeechPerHit = 0f,
    bool Stun = false,
    bool Poison = false,
    bool Hack = false,
    bool Spark = false,
    float StatusDuration = 0f);

/// <summary>
/// 降り注ぐ爆発（敵を狙って次々に落ちる）
/// </summary>
/// <param name="Count">数</param>
/// <param name="Damage">1発のダメージ</param>
/// <param name="Radius">1発の半径（px）</param>
/// <param name="Interval">間隔（秒）</param>
public sealed record SpBarrage(int Count, float Damage, float Radius, float Interval);

/// <summary>
/// SPスキルの定義
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Group">分類</param>
/// <param name="Name">表示名</param>
/// <param name="Tag">効果の種類を表すタグ</param>
/// <param name="Description">説明文</param>
/// <param name="IconPath">アイコン（テクスチャのパス）</param>
/// <param name="Burst">衝撃波（なければ null）</param>
/// <param name="Barrage">降り注ぐ爆発（なければ null）</param>
/// <param name="Buff">時間で切れる効果</param>
/// <param name="BuffDuration">時間で切れる効果の長さ（秒）</param>
/// <param name="Heal">すぐに回復する量</param>
/// <param name="RefreshSkills">スキルの待ち時間をなくすか</param>
public sealed record SpSkillDefinition(
    SpSkillType Type,
    SpSkillGroup Group,
    string Name,
    string Tag,
    string Description,
    string IconPath,
    SpBurst? Burst = null,
    SpBarrage? Barrage = null,
    BattleBuff Buff = default,
    float BuffDuration = 0f,
    float Heal = 0f,
    bool RefreshSkills = false)
{
    /// <summary>
    /// 敵1体に与えるダメージの合計の目安（衝撃波と、降り注ぐ爆発の一部）
    /// </summary>
    public float Damage => (Burst == null ? 0f : Burst.Damage * Burst.Waves)
        + (Barrage == null ? 0f : Barrage.Damage * Barrage.Count * BARRAGE_HIT_RATE);

    /// <summary>
    /// 降り注ぐ爆発のうち、1体の敵に当たる割合の目安
    /// </summary>
    private const float BARRAGE_HIT_RATE = 0.2f;

    /// <summary>
    /// 衝撃波の色合い（与える効果から決める）
    /// </summary>
    public SpTone Tone => this switch
    {
        { Group: SpSkillGroup.Boost } => SpTone.Power,
        { Burst.Poison: true } => SpTone.Poison,
        { Burst.Stun: true } => SpTone.Ice,
        { Burst.Spark: true } => SpTone.Spark,
        { Burst.LeechPerHit: > 0f } => SpTone.Blood,
        { Group: SpSkillGroup.Disrupt } => SpTone.Hack,
        _ => SpTone.Fire,
    };

    /// <summary>
    /// 効果の長さの表示（秒）
    /// </summary>
    public float DisplayDuration => Math.Max(BuffDuration, Burst?.StatusDuration ?? 0f);

    /// <summary>
    /// 発動した後も時間をかけて続くか
    /// </summary>
    public bool TakesTime => BuffDuration > 0f || Barrage != null || Burst is { Waves: > 1 };
}

/// <summary>
/// SPスキルのマスタ
/// </summary>
public static class SpSkillCatalog
{
    /// <summary>
    /// 選択可能なSPスキル（選択画面の並び順）
    /// </summary>
    public static readonly IReadOnlyList<SpSkillDefinition> All = new[]
    {
        // 攻撃
        new SpSkillDefinition(SpSkillType.BigDamage, SpSkillGroup.Attack, "Mega Blast", "BURST",
            "衝撃波で300ダメージを与える", Icon("big_damage"), new SpBurst(300f)),
        new SpSkillDefinition(SpSkillType.TripleWave, SpSkillGroup.Attack, "Triple Wave", "BURST",
            "120ダメージの衝撃波を3回続けて放つ。後から来た敵にも当たる", Icon("triple_wave"), new SpBurst(120f, Waves: 3)),
        new SpSkillDefinition(SpSkillType.MeteorRain, SpSkillGroup.Attack, "Meteor Rain", "BLAST",
            "敵を狙って16個の隕石が落ち、大きな爆発で1発70ダメージを与える", Icon("meteor"), Barrage: new SpBarrage(16, 70f, 105f, 0.22f)),
        new SpSkillDefinition(SpSkillType.CarpetBomb, SpSkillGroup.Attack, "Carpet Bomb", "BLAST",
            "小さな爆弾を40発ばらまき、1発32ダメージで広く焼き払う。群れに強い", Icon("carpet"), Barrage: new SpBarrage(40, 32f, 75f, 0.09f)),
        new SpSkillDefinition(SpSkillType.BossBreaker, SpSkillGroup.Attack, "Boss Breaker", "BOSS",
            "衝撃波で100ダメージ。ボスには6倍のダメージを与える", Icon("boss_breaker"), new SpBurst(100f, BossMultiplier: 6f)),
        new SpSkillDefinition(SpSkillType.VampireWave, SpSkillGroup.Attack, "Vampire Wave", "LEECH",
            "衝撃波で150ダメージを与え、当たった敵1体につきHPを25吸い取る", Icon("vampire"), new SpBurst(150f, LeechPerHit: 25f)),
        new SpSkillDefinition(SpSkillType.ScrapStorm, SpSkillGroup.Attack, "Scrap Storm", "SCRAP",
            "衝撃波で160ダメージを与え、10秒間スクラップの量を2.5倍、集める範囲を1.6倍にする", Icon("scrap_storm"), new SpBurst(160f),
            Buff: new() { Bonus = new() { ScrapGainRate = 1.5f, ScrapRangeRate = 0.6f } }, BuffDuration: 10f),
        new SpSkillDefinition(SpSkillType.CriticalWave, SpSkillGroup.Attack, "Critical Wave", "CRIT",
            "衝撃波で80ダメージを与え、10秒間の会心率を50%上げる", Icon("critical"), new SpBurst(80f),
            Buff: new() { Bonus = new() { CritRate = 0.5f } }, BuffDuration: 10f),
        new SpSkillDefinition(SpSkillType.SolarFlare, SpSkillGroup.Attack, "Solar Flare", "POISON",
            "灼熱の衝撃波で200ダメージを与え、敵を毒状態にする。レーザーの「過熱」につながる", Icon("solar"), new SpBurst(200f, Poison: true)),
        new SpSkillDefinition(SpSkillType.ShatterFall, SpSkillGroup.Attack, "Shatter Fall", "STUN",
            "衝撃波で敵を止め、そこへ12発の爆発を落とす。止まった敵への爆発は「粉砕」で2倍になる", Icon("shatter"),
            new SpBurst(20f, Stun: true, StatusDuration: 4f), new SpBarrage(12, 45f, 95f, 0.25f)),

        // 妨害
        new SpSkillDefinition(SpSkillType.Stun, SpSkillGroup.Disrupt, "Stun Wave", "STUN",
            "衝撃波で100ダメージを与え、命中した敵をスタンさせる", Icon("stun"), new SpBurst(100f, Stun: true)),
        new SpSkillDefinition(SpSkillType.AttackDown, SpSkillGroup.Disrupt, "ATK Down", "DEBUFF",
            "衝撃波で50ダメージを与え、10秒間敵の攻撃力を半減させる", Icon("attack_down"), new SpBurst(50f),
            Buff: new() { EnemyAtkCut = 0.5f }, BuffDuration: 10f),
        new SpSkillDefinition(SpSkillType.FireRateDown, SpSkillGroup.Disrupt, "Fire Rate Down", "DEBUFF",
            "衝撃波で50ダメージを与え、10秒間敵の発射間隔を2倍にする", Icon("fire_rate_down"), new SpBurst(50f),
            Buff: new() { EnemyFireDelay = 1f }, BuffDuration: 10f),
        new SpSkillDefinition(SpSkillType.Hack, SpSkillGroup.Disrupt, "Hack", "HACK",
            "衝撃波で30ダメージを与え、命中した敵を8秒間ハッキングする。ハッキングされた敵は他の敵を攻撃する", Icon("hack"),
            new SpBurst(30f, Hack: true, StatusDuration: 8f)),
        new SpSkillDefinition(SpSkillType.Spark, SpSkillGroup.Disrupt, "Spark", "SPARK",
            "衝撃波で60ダメージを与え、命中した敵を8秒間感電させる（移動速度・射撃速度ダウン）", Icon("spark"),
            new SpBurst(60f, Spark: true, StatusDuration: 8f)),
        new SpSkillDefinition(SpSkillType.PlagueWave, SpSkillGroup.Disrupt, "Plague Wave", "POISON",
            "衝撃波で敵を毒状態にし、12秒間の毒のダメージを4倍にする", Icon("plague"), new SpBurst(20f, Poison: true, StatusDuration: 12f),
            Buff: new() { Bonus = new() { PoisonRate = 3f } }, BuffDuration: 12f),
        new SpSkillDefinition(SpSkillType.AbsoluteZero, SpSkillGroup.Disrupt, "Absolute Zero", "STUN",
            "ダメージはないが、命中した敵を5秒間凍りつかせる", Icon("zero"), new SpBurst(0f, Stun: true, StatusDuration: 5f)),
        new SpSkillDefinition(SpSkillType.ThunderStorm, SpSkillGroup.Disrupt, "Thunder Storm", "SPARK",
            "70ダメージの電撃の波を2回放ち、敵を5秒間感電させる", Icon("thunder"), new SpBurst(70f, Waves: 2, Spark: true, StatusDuration: 5f)),
        new SpSkillDefinition(SpSkillType.VirusStorm, SpSkillGroup.Disrupt, "Virus Storm", "HACK",
            "命中した敵を5秒間ハッキングし、毒も与える。同士討ちの間に毒で弱らせる", Icon("virus"),
            new SpBurst(20f, Hack: true, Poison: true, StatusDuration: 5f)),
        new SpSkillDefinition(SpSkillType.TotalJam, SpSkillGroup.Disrupt, "Total Jam", "DEBUFF",
            "14秒間、敵の攻撃力を35%下げ、発射間隔を1.6倍にする", Icon("jam"),
            Buff: new() { EnemyAtkCut = 0.35f, EnemyFireDelay = 0.6f }, BuffDuration: 14f),

        // 強化と守り
        new SpSkillDefinition(SpSkillType.Barrier, SpSkillGroup.Boost, "Barrier", "SHIELD",
            "6秒間、あらゆる攻撃を防ぐ無敵バリアを張る", Icon("barrier"), Buff: new() { Barrier = 1 }, BuffDuration: 6f),
        new SpSkillDefinition(SpSkillType.FullRepair, SpSkillGroup.Boost, "Full Repair", "REPAIR",
            "船のHPを600回復し、8秒間毎秒30ずつ回復する", Icon("repair"), Buff: new() { Regen = 30f }, BuffDuration: 8f, Heal: 600f),
        new SpSkillDefinition(SpSkillType.Fortress, SpSkillGroup.Boost, "Fortress", "DEFENSE",
            "14秒間、船の防御を80上げ、攻撃の20%をかわす", Icon("fortress"),
            Buff: new() { ShipDef = 80f, Bonus = new() { DodgeRate = 0.2f } }, BuffDuration: 14f),
        new SpSkillDefinition(SpSkillType.Overclock, SpSkillGroup.Boost, "Overclock", "WEAPON",
            "10秒間、武器の発射速度を80%上げる", Icon("overclock"), Buff: new() { FireRate = 0.8f }, BuffDuration: 10f),
        new SpSkillDefinition(SpSkillType.PowerSurge, SpSkillGroup.Boost, "Power Surge", "WEAPON",
            "8秒間、すべてのダメージを2倍にする", Icon("surge"), Buff: new() { ShipAtk = 1f }, BuffDuration: 8f),
        new SpSkillDefinition(SpSkillType.BulletStorm, SpSkillGroup.Boost, "Bullet Storm", "BULLET",
            "8秒間、同時に撃つ弾を2発増やし、貫通を2上げる", Icon("bullet_storm"),
            Buff: new() { Bonus = new() { ExtraShots = 2, PierceBonus = 2 } }, BuffDuration: 8f),
        new SpSkillDefinition(SpSkillType.GiantRounds, SpSkillGroup.Boost, "Giant Rounds", "BULLET",
            "10秒間、弾の大きさを2倍、爆発の範囲を1.5倍、攻撃力を1.3倍にする", Icon("giant"),
            Buff: new() { ShipAtk = 0.3f, Bonus = new() { BulletSizeRate = 1f, BlastRadiusRate = 0.5f } }, BuffDuration: 10f),
        new SpSkillDefinition(SpSkillType.EvolveDrive, SpSkillGroup.Boost, "Evolve Drive", "EVOLVE",
            "10秒間、すべての武器の進化を引き出す（全方位射撃・分裂爆発・分岐レーザー・全周放射・連鎖電撃・毒の連鎖）", Icon("evolve"),
            Buff: new() { Bonus = new() { Evolutions = EvolutionCatalog.EVERYTHING } }, BuffDuration: 10f),
        new SpSkillDefinition(SpSkillType.InfiniteAmmo, SpSkillGroup.Boost, "Infinite Ammo", "WEAPON",
            "12秒間、リロードや冷却の時間を60%縮め、発射速度を35%上げる", Icon("ammo"),
            Buff: new() { FireRate = 0.35f, Bonus = new() { LockTimeReduction = 0.6f } }, BuffDuration: 12f),
        new SpSkillDefinition(SpSkillType.SkillRefresh, SpSkillGroup.Boost, "Skill Refresh", "SKILL",
            "すべてのスキルの待ち時間をなくし、12秒間の待ち時間を30%短くする", Icon("refresh"),
            Buff: new() { Bonus = new() { CooldownReduction = 0.3f } }, BuffDuration: 12f, RefreshSkills: true),
    };

    private static readonly Dictionary<SpSkillType, SpSkillDefinition> _byType = All.ToDictionary(d => d.Type);

    /// <summary>
    /// 種類から定義を取得する
    /// </summary>
    public static SpSkillDefinition Get(SpSkillType type) =>
        _byType.TryGetValue(type, out SpSkillDefinition? def)
            ? def
            : throw new ArgumentOutOfRangeException(nameof(type), type, "未定義のSPスキル");

    /// <summary>
    /// 分類の表示名
    /// </summary>
    public static string GroupName(SpSkillGroup group) => group switch
    {
        SpSkillGroup.Attack => "攻撃",
        SpSkillGroup.Disrupt => "妨害",
        SpSkillGroup.Boost => "強化・守り",
        _ => "",
    };

    private static string Icon(string name) => $"res://assets/icons/ui/sp_{name}.tres";
}
