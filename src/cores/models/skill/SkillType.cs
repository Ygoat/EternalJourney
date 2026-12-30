namespace EternalJourney.Cores.Models.Skill;

/// <summary>
/// スキル種別（セーブには名前で残すので、名前は変えない）
/// </summary>
public enum SkillType
{
    None = 0,
    ShipAtkUp,
    ShipSpdUp,
    ShipDefUp,
    WeaponAtkUp,
    WeaponSpdUp,
    BulletAtkUp,
    BulletSpdUp,
    BulletDefUp,
    Heal,
    Regen,

    // 攻撃
    CriticalEye,
    Overdrive,
    Berserk,
    BossHunter,
    LastStand,
    QuickReload,

    // 武器
    MultiShot,
    BigShot,
    LongRange,
    BlastRadius,
    Venom,
    ChainBlast,
    EvolveShot,
    EvolveBeam,

    // 守りと支援
    Shield,
    Vampire,
    EmergencyRepair,
    Jammer,
    ScrapBoost,
    SpCharge,
}

/// <summary>
/// スキルの分類（選択画面のタブ）
/// </summary>
public enum SkillGroup
{
    Attack,
    Weapon,
    Support,
}
