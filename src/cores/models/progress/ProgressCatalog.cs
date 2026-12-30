namespace EternalJourney.Cores.Models.Progress;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// コアで買うものの種類
/// </summary>
public enum ProgressKind
{
    /// <summary>
    /// 船そのもの
    /// </summary>
    Ship,

    /// <summary>
    /// 船の恒久強化
    /// </summary>
    ShipUpgrade,

    Weapon,

    SpSkill,

    Crew,
}

/// <summary>
/// 船の恒久強化の種類
/// </summary>
public enum ShipUpgrade
{
    Hull,
    Armor,
    Attack,
    FireRate,
    ScrapRange,
    SpGain,
    Cooldown,
}

/// <summary>
/// 段階のある強化
/// </summary>
/// <param name="MaxLevel">最大レベル</param>
/// <param name="BasePrice">レベル 0 から 1 にする値段</param>
/// <param name="Growth">1レベルごとに値段が何倍になるか</param>
/// <param name="Effect">そのレベルでの効果の表示</param>
public sealed record UpgradeTrack(int MaxLevel, int BasePrice, float Growth, Func<int, string> Effect)
{
    /// <summary>
    /// 今のレベルから次へ上げる値段（5 コア単位）
    /// </summary>
    public int PriceAt(int level) => (int)MathF.Round(BasePrice * MathF.Pow(Growth, level) / 5f) * 5;
}

/// <summary>
/// コアで解放・強化するもの
/// </summary>
/// <param name="Id">セーブに残す名前（並び順や番号が変わっても指すものが変わらないようにする）</param>
/// <param name="Kind">種類</param>
/// <param name="Name">表示名</param>
/// <param name="Trait">特性名（なければ空）</param>
/// <param name="Description">説明文</param>
/// <param name="IconPath">アイコン</param>
/// <param name="UnlockPrice">解放の値段（0 なら最初から使える）</param>
/// <param name="Upgrade">強化（なければ null）</param>
public sealed record ProgressItem(
    string Id,
    ProgressKind Kind,
    string Name,
    string Trait,
    string Description,
    string IconPath,
    int UnlockPrice,
    UpgradeTrack? Upgrade);

/// <summary>
/// コアで解放・強化するもののマスタ（値段と効果はここにまとめる）
/// </summary>
public static class ProgressCatalog
{
    /// <summary>
    /// 武器の威力がレベルごとに増える割合
    /// </summary>
    public const float WEAPON_ATK_PER_LEVEL = 0.06f;

    /// <summary>
    /// セーブに残す名前
    /// </summary>
    public static string IdOf(WeaponType type) => $"Weapon.{type}";

    public static string IdOf(SpSkillType type) => $"SpSkill.{type}";

    public static string IdOf(ShipType type) => $"Ship.{type}";

    public static string IdOf(ShipUpgrade type) => $"Upgrade.{type}";

    public static string IdOfCrew(int crewId) => $"Crew.{crewId}";

    private static readonly Dictionary<string, int> UnlockPrices = new()
    {
        [IdOf(WeaponType.Scatter)] = 60,
        [IdOf(WeaponType.Gatling)] = 60,
        [IdOf(WeaponType.Penetrate)] = 60,
        [IdOf(WeaponType.Homing)] = 70,
        [IdOf(WeaponType.Cold)] = 90,
        [IdOf(WeaponType.Wave)] = 100,
        [IdOf(WeaponType.Missile)] = 110,
        [IdOf(WeaponType.Toxic)] = 120,
        [IdOf(WeaponType.Ricochet)] = 130,
        [IdOf(WeaponType.Mine)] = 140,
        [IdOf(WeaponType.Explosion)] = 160,
        [IdOf(WeaponType.FreezeLaser)] = 170,
        [IdOf(WeaponType.Leech)] = 180,
        [IdOf(WeaponType.SwarmMissile)] = 190,
        [IdOf(WeaponType.Boomerang)] = 200,
        [IdOf(WeaponType.CorrosionLaser)] = 220,
        [IdOf(WeaponType.Cluster)] = 230,
        [IdOf(WeaponType.PiercingLaser)] = 240,
        [IdOf(WeaponType.Virus)] = 250,
        [IdOf(WeaponType.Napalm)] = 260,
        [IdOf(WeaponType.PlasmaTorch)] = 280,
        [IdOf(WeaponType.CryoBomb)] = 290,
        [IdOf(WeaponType.Thunder)] = 310,
        [IdOf(WeaponType.Sniper)] = 340,
        [IdOf(WeaponType.Tesla)] = 360,
        [IdOf(WeaponType.PlasmaOrb)] = 390,
        [IdOf(WeaponType.MegaBeam)] = 420,

        [IdOf(SpSkillType.AttackDown)] = 60,
        [IdOf(SpSkillType.TripleWave)] = 70,
        [IdOf(SpSkillType.FireRateDown)] = 80,
        [IdOf(SpSkillType.ScrapStorm)] = 100,
        [IdOf(SpSkillType.CarpetBomb)] = 110,
        [IdOf(SpSkillType.FullRepair)] = 120,
        [IdOf(SpSkillType.SkillRefresh)] = 130,
        [IdOf(SpSkillType.Spark)] = 140,
        [IdOf(SpSkillType.VampireWave)] = 160,
        [IdOf(SpSkillType.PlagueWave)] = 160,
        [IdOf(SpSkillType.Overclock)] = 170,
        [IdOf(SpSkillType.CriticalWave)] = 180,
        [IdOf(SpSkillType.TotalJam)] = 190,
        [IdOf(SpSkillType.Fortress)] = 190,
        [IdOf(SpSkillType.Barrier)] = 200,
        [IdOf(SpSkillType.ThunderStorm)] = 220,
        [IdOf(SpSkillType.InfiniteAmmo)] = 230,
        [IdOf(SpSkillType.BossBreaker)] = 240,
        [IdOf(SpSkillType.MeteorRain)] = 250,
        [IdOf(SpSkillType.GiantRounds)] = 260,
        [IdOf(SpSkillType.AbsoluteZero)] = 280,
        [IdOf(SpSkillType.Hack)] = 290,
        [IdOf(SpSkillType.SolarFlare)] = 300,
        [IdOf(SpSkillType.PowerSurge)] = 310,
        [IdOf(SpSkillType.BulletStorm)] = 320,
        [IdOf(SpSkillType.ShatterFall)] = 340,
        [IdOf(SpSkillType.VirusStorm)] = 360,
        [IdOf(SpSkillType.EvolveDrive)] = 420,

        [IdOfCrew(18)] = 120,
        [IdOfCrew(17)] = 200,
        [IdOfCrew(13)] = 280,
        [IdOfCrew(3)] = 320,
        [IdOfCrew(4)] = 450,
        [IdOf(ShipType.Heavy)] = 600,
        [IdOf(ShipType.Assault)] = 850,
    };

    /// <summary>
    /// すべて（格納庫の並び順）
    /// </summary>
    public static readonly IReadOnlyList<ProgressItem> All = Build();

    private static readonly Dictionary<string, ProgressItem> _byId = All.ToDictionary(item => item.Id);

    /// <summary>
    /// 名前から探す（知らない名前なら null）
    /// </summary>
    public static ProgressItem? Find(string id) => _byId.GetValueOrDefault(id);

    private static ProgressItem[] Build()
    {
        var items = new List<ProgressItem>();
        items.AddRange(ShipCatalog.All.Select(ship =>
            Item(IdOf(ship.Type), ProgressKind.Ship, ship.Name, ship.Trait, ship.Description, ship.IconPath, null)));
        items.AddRange(BuildShipUpgrades());
        items.AddRange(WeaponCatalog.All.Select(weapon =>
            Item(IdOf(weapon.Type), ProgressKind.Weapon, weapon.Name, weapon.Trait, weapon.Description, weapon.IconPath,
                new UpgradeTrack(10, 25, 1.35f, level => $"威力 {Percent(WEAPON_ATK_PER_LEVEL * level)}"))));
        items.AddRange(SpSkillCatalog.All.Select(sp =>
            Item(IdOf(sp.Type), ProgressKind.SpSkill, sp.Name, "SP", sp.Description, sp.IconPath, null)));
        items.AddRange(CrewCatalog.Commanders.Concat(CrewCatalog.Workers).Select(crew =>
            Item(IdOfCrew(crew.Id), ProgressKind.Crew, crew.Name, CrewCatalog.PersonalityName(crew.Personality),
                crew.Role == CrewRole.Commander ? "指揮官。作業クルーの持ち場を決める" : "作業クルー。銃座の操作と船の修理を担う",
                crew.IconPath,
                new UpgradeTrack(5, 40, 1.5f, level => CrewCatalog.PassiveText(crew.Trained(level).Passive)))));
        return items.ToArray();
    }

    private static ProgressItem Item(
        string id, ProgressKind kind, string name, string trait, string description, string icon, UpgradeTrack? upgrade) =>
        new(id, kind, name, trait, description, icon, UnlockPrices.GetValueOrDefault(id), upgrade);

    private static ProgressItem[] BuildShipUpgrades() => new[]
    {
        Upgrade(ShipUpgrade.Hull, "船体", "船の最大HPを増やす", "hull", new UpgradeTrack(10, 30, 1.35f, level => $"最大HP +{At(ShipUpgrade.Hull, level).ShipMaxHp:0}")),
        Upgrade(ShipUpgrade.Armor, "装甲", "受けるダメージを減らす", "armor", new UpgradeTrack(10, 30, 1.35f, level => $"装甲 +{At(ShipUpgrade.Armor, level).ShipDef:0}")),
        Upgrade(ShipUpgrade.Attack, "主砲出力", "すべてのダメージを増やす", "skill_weapon_atk", new UpgradeTrack(10, 40, 1.35f, level => $"全ダメージ {Percent(At(ShipUpgrade.Attack, level).AtkRate)}")),
        Upgrade(ShipUpgrade.FireRate, "連射機構", "射撃と照射の間隔を短くする", "skill_weapon_spd", new UpgradeTrack(10, 40, 1.35f, level => $"射撃間隔 -{At(ShipUpgrade.FireRate, level).FireIntervalReduction * 100f:0.#}%")),
        Upgrade(ShipUpgrade.ScrapRange, "回収装置", "落ちた物を集める範囲を広げる", "magnet", new UpgradeTrack(5, 25, 1.5f, level => $"回収範囲 {Percent(At(ShipUpgrade.ScrapRange, level).ScrapRangeRate)}")),
        Upgrade(ShipUpgrade.SpGain, "SP動力", "エナジーコアで溜まるSPを増やす", "target_sp", new UpgradeTrack(10, 30, 1.35f, level => $"SP獲得 {Percent(At(ShipUpgrade.SpGain, level).SpGainRate)}")),
        Upgrade(ShipUpgrade.Cooldown, "冷却装置", "スキルの再使用を早める", "target_skill", new UpgradeTrack(10, 30, 1.35f, level => $"スキル待ち時間 -{At(ShipUpgrade.Cooldown, level).CooldownReduction * 100f:0.#}%")),
    };

    private static ProgressItem Upgrade(ShipUpgrade type, string name, string description, string icon, UpgradeTrack track) =>
        Item(IdOf(type), ProgressKind.ShipUpgrade, name, "", description, $"res://assets/icons/ui/{icon}.tres", track);

    private static string Percent(float rate) => $"+{rate * 100f:0.#}%";

    /// <summary>
    /// 船の恒久強化1種類の、そのレベルでの効果
    /// </summary>
    private static ResearchBonus At(ShipUpgrade type, int level) => AddUpgrade(default, type, level);

    /// <summary>
    /// 船の恒久強化を強化値に足す
    /// </summary>
    public static ResearchBonus AddUpgrade(ResearchBonus bonus, ShipUpgrade type, int level) => type switch
    {
        ShipUpgrade.Hull => bonus with { ShipMaxHp = bonus.ShipMaxHp + 40f * level },
        ShipUpgrade.Armor => bonus with { ShipDef = bonus.ShipDef + 4f * level },
        ShipUpgrade.Attack => bonus with { AtkRate = bonus.AtkRate + 0.05f * level },
        ShipUpgrade.FireRate => bonus with { FireIntervalReduction = bonus.FireIntervalReduction + 0.02f * level },
        ShipUpgrade.ScrapRange => bonus with { ScrapRangeRate = bonus.ScrapRangeRate + 0.10f * level },
        ShipUpgrade.SpGain => bonus with { SpGainRate = bonus.SpGainRate + 0.06f * level },
        ShipUpgrade.Cooldown => bonus with { CooldownReduction = bonus.CooldownReduction + 0.02f * level },
        _ => bonus,
    };
}
