namespace EternalJourney.Cores.Models.Skill;

public static class SkillInfo
{
    public static string GetName(SkillType type) => type switch
    {
        SkillType.ShipAtkUp   => "Ship ATK Up",
        SkillType.ShipSpdUp   => "Ship SPD Up",
        SkillType.ShipDefUp   => "Ship DEF Up",
        SkillType.WeaponAtkUp => "Weapon ATK Up",
        SkillType.WeaponSpdUp => "Weapon SPD Up",
        SkillType.BulletAtkUp => "Bullet ATK Up",
        SkillType.BulletSpdUp => "Bullet SPD Up",
        SkillType.BulletDefUp => "Bullet DEF Up",
        SkillType.Heal        => "Heal",
        SkillType.Regen       => "Regen",
        _                     => "",
    };

    /// <summary>
    /// スキルの効果対象を表すタグ（説明パネルに出す）
    /// </summary>
    public static string GetTag(SkillType type) => type switch
    {
        SkillType.ShipAtkUp or SkillType.ShipSpdUp or SkillType.ShipDefUp => "SHIP",
        SkillType.WeaponAtkUp or SkillType.WeaponSpdUp => "WEAPON",
        SkillType.BulletAtkUp or SkillType.BulletSpdUp or SkillType.BulletDefUp => "BULLET",
        SkillType.Heal or SkillType.Regen => "REPAIR",
        _ => "",
    };

    /// <summary>
    /// スキルのクールタイム（秒）。強力なものほど長い
    /// </summary>
    public static float GetCooldown(SkillType type) => type switch
    {
        SkillType.BulletSpdUp => 10f,
        SkillType.ShipSpdUp   => 12f,
        SkillType.BulletDefUp => 12f,
        SkillType.ShipAtkUp   => 15f,
        SkillType.WeaponSpdUp => 15f,
        SkillType.ShipDefUp   => 18f,
        SkillType.BulletAtkUp => 18f,
        SkillType.WeaponAtkUp => 20f,
        SkillType.Heal        => 22f,
        SkillType.Regen       => 25f,
        _                     => 20f,
    };

    /// <summary>
    /// スキルのアイコン（テクスチャのパス）
    /// </summary>
    public static string GetIcon(SkillType type) => type switch
    {
        SkillType.ShipAtkUp   => "res://assets/icons/ui/skill_ship_atk.tres",
        SkillType.ShipSpdUp   => "res://assets/icons/ui/skill_ship_spd.tres",
        SkillType.ShipDefUp   => "res://assets/icons/ui/skill_ship_def.tres",
        SkillType.WeaponAtkUp => "res://assets/icons/ui/skill_weapon_atk.tres",
        SkillType.WeaponSpdUp => "res://assets/icons/ui/skill_weapon_spd.tres",
        SkillType.BulletAtkUp => "res://assets/icons/ui/skill_bullet_atk.tres",
        SkillType.BulletSpdUp => "res://assets/icons/ui/skill_bullet_spd.tres",
        SkillType.BulletDefUp => "res://assets/icons/ui/skill_bullet_def.tres",
        SkillType.Heal        => "res://assets/icons/ui/skill_heal.tres",
        SkillType.Regen       => "res://assets/icons/ui/skill_regen.tres",
        _                     => "res://assets/icons/ui/skill_ship_atk.tres",
    };

    public static string GetDescription(SkillType type) => type switch
    {
        SkillType.ShipAtkUp   => "自機の攻撃補正を強化する。\nスタックごとに攻撃力+30%。最大4スタック。持続10秒。",
        SkillType.ShipSpdUp   => "自機の移動速度を上昇させる。\nスタックごとに速度+20%。最大4スタック。持続10秒。",
        SkillType.ShipDefUp   => "自機の防御力を強化する。\nスタックごとに防御力+5。最大4スタック。持続10秒。",
        SkillType.WeaponAtkUp => "武器の攻撃倍率を強化する。\nスタックごとに攻撃力+50%。最大4スタック。持続10秒。",
        SkillType.WeaponSpdUp => "武器の発射速度を上昇させる。\nスタックごとに発射速度+20%。最大4スタック。持続10秒。",
        SkillType.BulletAtkUp => "弾丸の攻撃倍率を強化する。\nスタックごとに攻撃力+25%。最大4スタック。持続10秒。",
        SkillType.BulletSpdUp => "弾丸の飛行速度を上昇させる。\nスタックごとに弾速+15%。最大4スタック。持続10秒。",
        SkillType.BulletDefUp => "弾丸の防御貫通力を高める。\nスタックごとに貫通値+3。最大4スタック。持続10秒。",
        SkillType.Heal        => "自機のHPを即時回復する。",
        SkillType.Regen       => "一定時間、毎秒HPを回復し続ける。\n効果は重ねがけ可能。",
        _                     => "",
    };
}
