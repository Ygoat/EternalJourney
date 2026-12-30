namespace EternalJourney.Cores.Models.Skill;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// 発動した瞬間に1回だけ起きる効果
/// </summary>
/// <param name="Heal">回復量</param>
/// <param name="MissingHeal">減っているHPに対する回復の割合</param>
/// <param name="Sp">溜まるSP（%）</param>
public readonly record struct SkillInstant(float Heal = 0f, float MissingHeal = 0f, float Sp = 0f);

/// <summary>
/// スキルの定義
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Group">分類</param>
/// <param name="Name">表示名</param>
/// <param name="Tag">効果の対象を表すタグ</param>
/// <param name="Description">説明文</param>
/// <param name="Cooldown">待ち時間（秒。強力なものほど長い）</param>
/// <param name="IconPath">アイコン</param>
/// <param name="Buff">時間で切れる効果（1回分）</param>
/// <param name="Duration">効果の長さ（秒。0 なら瞬間の効果だけ）</param>
/// <param name="MaxStacks">重ね掛けできる回数</param>
/// <param name="Instant">瞬間の効果</param>
/// <param name="Extendable">研究の「効果延長」で伸びるか（回復と無敵は伸びない）</param>
public sealed record SkillDefinition(
    SkillType Type,
    SkillGroup Group,
    string Name,
    string Tag,
    string Description,
    float Cooldown,
    string IconPath,
    BattleBuff Buff = default,
    float Duration = 0f,
    int MaxStacks = 1,
    SkillInstant Instant = default,
    bool Extendable = true)
{
    /// <summary>
    /// 船を回復するか
    /// </summary>
    public bool Heals => Instant.Heal > 0f || Instant.MissingHeal > 0f || Buff.Regen > 0f || Buff.Bonus.KillHeal > 0f;

    /// <summary>
    /// 効果延長が効くか
    /// </summary>
    public bool CanExtend => Duration > 0f && Extendable;

    /// <summary>
    /// 説明文（効果の長さと重ね掛けの回数つき）
    /// </summary>
    public string FullDescription
    {
        get
        {
            string time = Duration > 0f ? $"持続{Duration:0.#}秒。" : "";
            string stack = MaxStacks > 1 ? $"最大{MaxStacks}回まで重ねられる。" : "";
            return time.Length + stack.Length > 0 ? $"{Description}\n{time}{stack}" : Description;
        }
    }
}

/// <summary>
/// スキルのマスタ
/// </summary>
public static class SkillCatalog
{
    /// <summary>
    /// 強化の基本の長さ（秒）
    /// </summary>
    public const float BASE_DURATION = 10f;

    /// <summary>
    /// 強化を重ねられる回数
    /// </summary>
    public const int BASE_STACKS = 3;

    /// <summary>
    /// 選べるスキル（選択画面の並び順）
    /// </summary>
    public static readonly IReadOnlyList<SkillDefinition> All = new[]
    {
        // 攻撃
        Stacking(SkillType.ShipAtkUp, SkillGroup.Attack, "Ship ATK Up", "SHIP", "船の攻撃補正を強める。\n1回ごとに攻撃力 +30%。", 15f, "skill_ship_atk",
            new() { ShipAtk = 0.3f }),
        Stacking(SkillType.WeaponAtkUp, SkillGroup.Attack, "Weapon ATK Up", "WEAPON", "武器の攻撃倍率を強める。\n1回ごとに攻撃力 +50%。", 20f, "skill_weapon_atk",
            new() { WeaponAtk = 0.5f }),
        Stacking(SkillType.BulletAtkUp, SkillGroup.Attack, "Bullet ATK Up", "BULLET", "弾の攻撃倍率を強める。\n1回ごとに攻撃力 +25%。", 18f, "skill_bullet_atk",
            new() { BulletAtk = 0.25f }),
        Stacking(SkillType.WeaponSpdUp, SkillGroup.Attack, "Weapon SPD Up", "WEAPON", "武器の発射速度を上げる。\n1回ごとに発射速度 +20%。", 15f, "skill_weapon_spd",
            new() { FireRate = 0.2f }),
        Stacking(SkillType.CriticalEye, SkillGroup.Attack, "Critical Eye", "WEAPON", "急所を狙い、ときどき威力が2倍になる。\n1回ごとに会心率 +15%。", 16f, "skill_critical",
            new() { Bonus = new() { CritRate = 0.15f } }),
        Stacking(SkillType.BossHunter, SkillGroup.Attack, "Boss Hunter", "BOSS", "ボスの弱点を見抜く。\n1回ごとにボスへのダメージ +40%。", 16f, "skill_boss",
            new() { Bonus = new() { BossDamageRate = 0.4f } }),
        Stacking(SkillType.LastStand, SkillGroup.Attack, "Last Stand", "SHIP", "船のHPが半分以下の間、力を振り絞る。\n1回ごとに攻撃力 +60%。", 16f, "skill_last_stand",
            new() { Bonus = new() { LastStandRate = 0.6f } }),
        Stacking(SkillType.QuickReload, SkillGroup.Attack, "Quick Reload", "WEAPON", "リロードや冷却など、撃てない時間を縮める。\n1回ごとに -20%。", 14f, "skill_reload",
            new() { Bonus = new() { LockTimeReduction = 0.2f } }),
        Single(SkillType.Overdrive, SkillGroup.Attack, "Overdrive", "WEAPON", "武器を限界まで回す。発射速度 +70%。\n代わりに船の防御が15下がる。", 22f, "skill_overdrive",
            new() { FireRate = 0.7f, ShipDef = -15f }, 8f),
        Single(SkillType.Berserk, SkillGroup.Attack, "Berserk", "SHIP", "守りを捨てて攻める。攻撃力 +100%。\n代わりに船の防御が30下がる。", 24f, "skill_berserk",
            new() { ShipAtk = 1f, ShipDef = -30f }, 8f),

        // 武器
        Stacking(SkillType.BulletSpdUp, SkillGroup.Weapon, "Bullet SPD Up", "BULLET", "弾の飛ぶ速さを上げる。\n1回ごとに弾速 +8%。", 10f, "skill_bullet_spd",
            new() { BulletSpeed = 0.08f }),
        Stacking(SkillType.BulletDefUp, SkillGroup.Weapon, "Armor Pierce", "BULLET", "弾が敵と装甲を貫く。\n1回ごとに貫通 +1、装甲の無視 +3。", 12f, "skill_bullet_def",
            new() { ArmorPierce = 3f, Bonus = new() { PierceBonus = 1 } }),
        Single(SkillType.MultiShot, SkillGroup.Weapon, "Multi Shot", "BULLET", "弾を撃つ武器が、同時に撃つ弾を1発増やす。", 24f, "skill_multi_shot",
            new() { Bonus = new() { ExtraShots = 1 } }, 8f),
        Stacking(SkillType.BigShot, SkillGroup.Weapon, "Big Shot", "BULLET", "弾を大きくして当てやすくする。\n1回ごとにサイズ +35%。", 13f, "skill_big_shot",
            new() { Bonus = new() { BulletSizeRate = 0.35f } }),
        Stacking(SkillType.LongRange, SkillGroup.Weapon, "Long Range", "BEAM", "レーザーと放射を遠くまで届かせる。\n1回ごとに射程 +25%。", 13f, "skill_long_range",
            new() { Bonus = new() { ReachRate = 0.25f } }),
        Stacking(SkillType.BlastRadius, SkillGroup.Weapon, "Blast Radius", "BLAST", "爆発の範囲を広げる。\n1回ごとに範囲 +20%。", 15f, "skill_blast",
            new() { Bonus = new() { BlastRadiusRate = 0.2f } }),
        Stacking(SkillType.Venom, SkillGroup.Weapon, "Venom", "POISON", "毒を濃くする。\n1回ごとに毒のダメージ +80%、状態異常の長さ +20%。", 14f, "skill_venom",
            new() { Bonus = new() { PoisonRate = 0.8f, StatusDurationRate = 0.2f } }),
        Stacking(SkillType.ChainBlast, SkillGroup.Weapon, "Chain Blast", "BLAST", "倒した敵の爆発を強め、群れをまとめて壊す。\n1回ごとに誘爆のダメージ +70%。", 15f, "skill_chain",
            new() { Bonus = new() { ChainBlastRate = 0.7f } }),
        Single(SkillType.EvolveShot, SkillGroup.Weapon, "Evolve Shot", "BULLET", "進化を一時的に引き出す。\n弾は全方位にも飛び、爆発弾は分裂する。", 26f, "skill_evolve_shot",
            new() { Bonus = new() { Evolutions = Evolution.OmniShot | Evolution.SplitBlast } }, 8f),
        Single(SkillType.EvolveBeam, SkillGroup.Weapon, "Evolve Beam", "BEAM", "進化を一時的に引き出す。\nレーザーは枝分かれし、放射は全周に広がる。", 26f, "skill_evolve_beam",
            new() { Bonus = new() { Evolutions = Evolution.BranchBeam | Evolution.RingSpray } }, 8f),

        // 守りと支援
        Stacking(SkillType.ShipDefUp, SkillGroup.Support, "Ship DEF Up", "SHIP", "船の装甲を厚くする。\n1回ごとに防御 +20。", 18f, "skill_ship_def",
            new() { ShipDef = 20f }),
        Stacking(SkillType.ShipSpdUp, SkillGroup.Support, "Ship SPD Up", "SHIP", "船の身のこなしを軽くし、攻撃をかわす。\n1回ごとに回避率 +12%。", 14f, "skill_ship_spd",
            new() { Bonus = new() { DodgeRate = 0.12f } }),
        Single(SkillType.Shield, SkillGroup.Support, "Shield", "SHIP", "短い間、あらゆる攻撃を防ぐ。", 26f, "skill_shield",
            new() { Barrier = 1 }, 2.5f, extendable: false),
        Single(SkillType.Jammer, SkillGroup.Support, "Jammer", "ENEMY", "妨害電波で敵の攻撃力を30%下げる。", 18f, "skill_jammer",
            new() { EnemyAtkCut = 0.3f }, BASE_DURATION),
        Instant(SkillType.Heal, "Heal", "船のHPを250回復する。", 20f, "skill_heal", new SkillInstant(Heal: 250f)),
        Stacking(SkillType.Regen, SkillGroup.Support, "Regen", "REPAIR", "一定時間、毎秒HPを回復し続ける。\n1回ごとに毎秒100回復。", 25f, "skill_regen",
            new() { Regen = 100f }, extendable: false),
        Instant(SkillType.EmergencyRepair, "Emergency Repair", "減っているHPの60%を回復する。\n追い詰められているほど大きく戻る。", 28f, "skill_emergency", new SkillInstant(MissingHeal: 0.6f)),
        Stacking(SkillType.Vampire, SkillGroup.Support, "Vampire", "REPAIR", "敵を倒すたびにHPを吸い取る。\n1回ごとに撃破時の回復 +12。", 18f, "skill_vampire",
            new() { Bonus = new() { KillHeal = 12f } }),
        Single(SkillType.ScrapBoost, SkillGroup.Support, "Scrap Boost", "SCRAP", "スクラップの集まる量を60%、集める範囲を40%増やす。", 20f, "skill_scrap",
            new() { Bonus = new() { ScrapGainRate = 0.6f, ScrapRangeRate = 0.4f } }, BASE_DURATION),
        Instant(SkillType.SpCharge, "SP Charge", "SPゲージを12%溜める。", 22f, "skill_sp_charge", new SkillInstant(Sp: 12f), tag: "SP"),
    };

    private static readonly Dictionary<SkillType, SkillDefinition> _byType = All.ToDictionary(d => d.Type);

    /// <summary>
    /// 種類から定義を取得する
    /// </summary>
    public static SkillDefinition Get(SkillType type) =>
        _byType.TryGetValue(type, out SkillDefinition? def)
            ? def
            : throw new ArgumentOutOfRangeException(nameof(type), type, "未定義のスキル");

    /// <summary>
    /// 分類の表示名
    /// </summary>
    public static string GroupName(SkillGroup group) => group switch
    {
        SkillGroup.Attack => "攻撃",
        SkillGroup.Weapon => "武器",
        SkillGroup.Support => "守り・支援",
        _ => "",
    };

    private static string Icon(string name) => $"res://assets/icons/ui/{name}.tres";

    private static SkillDefinition Stacking(
        SkillType type, SkillGroup group, string name, string tag, string description, float cooldown, string icon, BattleBuff buff, bool extendable = true) =>
        new(type, group, name, tag, description, cooldown, Icon(icon), buff, BASE_DURATION, BASE_STACKS, Extendable: extendable);

    private static SkillDefinition Single(
        SkillType type, SkillGroup group, string name, string tag, string description, float cooldown, string icon, BattleBuff buff, float duration, bool extendable = true) =>
        new(type, group, name, tag, description, cooldown, Icon(icon), buff, duration, Extendable: extendable);

    private static SkillDefinition Instant(
        SkillType type, string name, string description, float cooldown, string icon, SkillInstant instant, string tag = "REPAIR") =>
        new(type, SkillGroup.Support, name, tag, description, cooldown, Icon(icon), Instant: instant);
}
