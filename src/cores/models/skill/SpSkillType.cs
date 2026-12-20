namespace EternalJourney.Cores.Models.Skill;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// SPスキルの種類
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
}

/// <summary>
/// SPスキルの定義
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Name">表示名</param>
/// <param name="Description">説明文</param>
/// <param name="Damage">衝撃波のダメージ</param>
/// <param name="Stun">命中した敵をスタンさせるか</param>
/// <param name="EnemyAtkMultiplier">デバフ中の敵攻撃力倍率（1 で効果なし）</param>
/// <param name="EnemyFireIntervalMultiplier">デバフ中の敵発射間隔倍率（1 で効果なし）</param>
/// <param name="DebuffDuration">デバフの持続時間（秒、0 でデバフなし）</param>
/// <param name="IconPath">アイコン（テクスチャのパス）</param>
/// <param name="BarrierDuration">船のバリアの持続時間（秒、0 でバリアなし）</param>
/// <param name="Hack">命中した敵をハッキングするか</param>
/// <param name="Spark">命中した敵を感電させるか</param>
/// <param name="StatusDuration">ハッキング・感電の持続時間（秒）</param>
public sealed record SpSkillDefinition(
    SpSkillType Type,
    string Name,
    string Description,
    float Damage,
    bool Stun = false,
    float EnemyAtkMultiplier = 1f,
    float EnemyFireIntervalMultiplier = 1f,
    float DebuffDuration = 0f,
    string IconPath = "",
    float BarrierDuration = 0f,
    bool Hack = false,
    bool Spark = false,
    float StatusDuration = 0f
)
{
    /// <summary>
    /// 敵へのデバフを伴うか
    /// </summary>
    public bool HasDebuff => DebuffDuration > 0f;

    /// <summary>
    /// バリアを張るか
    /// </summary>
    public bool HasBarrier => BarrierDuration > 0f;

    /// <summary>
    /// 時間で切れる効果（デバフ・バリア）があるか
    /// </summary>
    public bool HasTimedEffect => HasDebuff || HasBarrier;

    /// <summary>
    /// 衝撃波を出すか（ダメージか、命中時の状態異常がある）
    /// </summary>
    public bool HasBurst => Damage > 0f || Stun || Hack || Spark;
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
        new SpSkillDefinition(SpSkillType.Stun, "Stun Wave",
            "衝撃波で100ダメージを与え、命中した敵をスタンさせる", 100f, Stun: true,
            IconPath: "res://assets/icons/ui/sp_stun.tres"),
        new SpSkillDefinition(SpSkillType.BigDamage, "Mega Blast",
            "衝撃波で300ダメージを与える", 300f,
            IconPath: "res://assets/icons/ui/sp_big_damage.tres"),
        new SpSkillDefinition(SpSkillType.AttackDown, "ATK Down",
            "衝撃波で50ダメージを与え、10秒間敵の攻撃力を半減させる", 50f,
            EnemyAtkMultiplier: 0.5f, DebuffDuration: 10f, IconPath: "res://assets/icons/ui/sp_attack_down.tres"),
        new SpSkillDefinition(SpSkillType.FireRateDown, "Fire Rate Down",
            "衝撃波で50ダメージを与え、10秒間敵の発射間隔を2倍にする", 50f,
            EnemyFireIntervalMultiplier: 2f, DebuffDuration: 10f, IconPath: "res://assets/icons/ui/sp_fire_rate_down.tres"),
        new SpSkillDefinition(SpSkillType.Barrier, "Barrier",
            "6秒間、あらゆる攻撃を防ぐ無敵バリアを張る", 0f,
            IconPath: "res://assets/icons/ui/sp_barrier.tres", BarrierDuration: 6f),
        new SpSkillDefinition(SpSkillType.Hack, "Hack",
            "衝撃波で30ダメージを与え、命中した敵を8秒間ハッキングする。ハッキングされた敵は他の敵を攻撃する", 30f,
            IconPath: "res://assets/icons/ui/sp_hack.tres", Hack: true, StatusDuration: 8f),
        new SpSkillDefinition(SpSkillType.Spark, "Spark",
            "衝撃波で60ダメージを与え、命中した敵を8秒間感電させる（移動速度・射撃速度ダウン）", 60f,
            IconPath: "res://assets/icons/ui/sp_spark.tres", Spark: true, StatusDuration: 8f),
    };

    private static readonly Dictionary<SpSkillType, SpSkillDefinition> _byType = All.ToDictionary(d => d.Type);

    /// <summary>
    /// 種類から定義を取得する
    /// </summary>
    public static SpSkillDefinition Get(SpSkillType type) =>
        _byType.TryGetValue(type, out SpSkillDefinition? def)
            ? def
            : throw new ArgumentOutOfRangeException(nameof(type), type, "未定義のSPスキル");
}
