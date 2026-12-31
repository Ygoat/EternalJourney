namespace EternalJourney.Cores.Models.Save;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Skill;

/// <summary>
/// 版2までのセーブに入っている、今はないスキル・SPスキルの読み替え
/// </summary>
public static class LegacySkills
{
    private const string SP_PREFIX = "SpSkill.";

    /// <summary>
    /// 前のスキルに働きが近い、今のスキル
    /// </summary>
    private static readonly Dictionary<string, SkillType> _skills = new()
    {
        ["ShipAtkUp"] = SkillType.PowerShot,
        ["WeaponAtkUp"] = SkillType.PowerShot,
        ["BulletAtkUp"] = SkillType.PowerShot,
        ["Berserk"] = SkillType.PowerShot,
        ["WeaponSpdUp"] = SkillType.RapidFire,
        ["Overdrive"] = SkillType.RapidFire,
        ["QuickReload"] = SkillType.RapidFire,
        ["MultiShot"] = SkillType.Salvo,
        ["EvolveShot"] = SkillType.Salvo,
        ["EvolveBeam"] = SkillType.Sweep,
        ["CriticalEye"] = SkillType.Critical,
        ["BossHunter"] = SkillType.Critical,
        ["LastStand"] = SkillType.Retaliate,
        ["BulletSpdUp"] = SkillType.SwiftShot,
        ["BigShot"] = SkillType.SwiftShot,
        ["BulletDefUp"] = SkillType.Pursuit,
        ["LongRange"] = SkillType.Extend,
        ["BlastRadius"] = SkillType.Bombard,
        ["Venom"] = SkillType.Amplify,
        ["ChainBlast"] = SkillType.Scatter,
        ["ShipDefUp"] = SkillType.Guard,
        ["Jammer"] = SkillType.Guard,
        ["ShipSpdUp"] = SkillType.Slowdown,
        ["Shield"] = SkillType.Shell,
        ["EmergencyRepair"] = SkillType.Shell,
        ["Heal"] = SkillType.Regenerate,
        ["Regen"] = SkillType.Regenerate,
        ["Vampire"] = SkillType.Drain,
        ["ScrapBoost"] = SkillType.Salvage,
        ["SpCharge"] = SkillType.Ignite,
    };

    /// <summary>
    /// 前のSPスキルに働きが近い、今のSPスキルと、前の解放の値段（ここにないものは殲滅にする）
    /// </summary>
    private static readonly Dictionary<string, (SpSkillType Type, int Price)> _spSkills = new()
    {
        ["Stun"] = (SpSkillType.AbsoluteZero, 0),
        ["BigDamage"] = (SpSkillType.Annihilate, 0),
        ["AttackDown"] = (SpSkillType.Annihilate, 60),
        ["TripleWave"] = (SpSkillType.Annihilate, 70),
        ["FireRateDown"] = (SpSkillType.Annihilate, 80),
        ["ScrapStorm"] = (SpSkillType.Annihilate, 100),
        ["CarpetBomb"] = (SpSkillType.Annihilate, 110),
        ["FullRepair"] = (SpSkillType.Annihilate, 120),
        ["SkillRefresh"] = (SpSkillType.Mobilize, 130),
        ["Spark"] = (SpSkillType.Thunderclap, 140),
        ["VampireWave"] = (SpSkillType.Annihilate, 160),
        ["PlagueWave"] = (SpSkillType.Pestilence, 160),
        ["Overclock"] = (SpSkillType.FullBurst, 170),
        ["CriticalWave"] = (SpSkillType.Annihilate, 180),
        ["TotalJam"] = (SpSkillType.Annihilate, 190),
        ["Fortress"] = (SpSkillType.Fortress, 190),
        ["Barrier"] = (SpSkillType.Fortress, 200),
        ["ThunderStorm"] = (SpSkillType.Thunderclap, 220),
        ["InfiniteAmmo"] = (SpSkillType.Sustain, 230),
        ["BossBreaker"] = (SpSkillType.Annihilate, 240),
        ["MeteorRain"] = (SpSkillType.Annihilate, 250),
        ["GiantRounds"] = (SpSkillType.Annihilate, 260),
        ["AbsoluteZero"] = (SpSkillType.AbsoluteZero, 280),
        ["Hack"] = (SpSkillType.Dominate, 290),
        ["SolarFlare"] = (SpSkillType.Hellfire, 300),
        ["PowerSurge"] = (SpSkillType.Annihilate, 310),
        ["BulletStorm"] = (SpSkillType.Annihilate, 320),
        ["ShatterFall"] = (SpSkillType.Sunder, 340),
        ["VirusStorm"] = (SpSkillType.Dominate, 360),
        ["EvolveDrive"] = (SpSkillType.Annihilate, 420),
    };

    /// <summary>
    /// セーブに書かれた名前のスキル（前の版の名前は読み替え、知らない名前は None にする）
    /// </summary>
    public static SkillType SkillOf(string? name) =>
        name is not null && Enum.TryParse(name, out SkillType type) && Enum.IsDefined(type) ? type
        : _skills.GetValueOrDefault(name ?? "");

    /// <summary>
    /// セーブに書かれた名前のSPスキル（前の版の名前は読み替え、知らない名前は殲滅にする）
    /// </summary>
    public static SpSkillType SpSkillOf(string? name) =>
        name is not null && Enum.TryParse(name, out SpSkillType type) && Enum.IsDefined(type) ? type
        : name is not null && _spSkills.TryGetValue(name, out (SpSkillType Type, int Price) old) ? old.Type
        : SpSkillType.Annihilate;

    /// <summary>
    /// 読み替えで重なったスキルを、選択画面の並び順で空いているものに入れ替える（枠の数は減らさない）
    /// </summary>
    public static Loadout? Refill(Loadout? loadout)
    {
        if (loadout?.Skills is not { Count: > 0 } skills)
        {
            return loadout;
        }
        SkillType[] kept = skills.Where(type => type != SkillType.None).Distinct().ToArray();
        return kept.Length == skills.Count
            ? loadout
            : loadout with { Skills = kept.Concat(SkillCatalog.All.Select(skill => skill.Type).Except(kept)).Take(skills.Count).ToArray() };
    }

    /// <summary>
    /// 版2までに解放したSPスキルを、今のものの解放に置き換える。払ったコアとの差額と、行き先が重なったぶんは返す
    /// </summary>
    public static ProgressData MigrateUnlocks(ProgressData progress)
    {
        var unlocked = new List<string>();
        long refund = 0;
        foreach (string id in (progress.Unlocked ?? Array.Empty<string>()).Where(id => id is not null).Distinct())
        {
            if (!id.StartsWith(SP_PREFIX, StringComparison.Ordinal))
            {
                unlocked.Add(id);
                continue;
            }
            if (!_spSkills.TryGetValue(id[SP_PREFIX.Length..], out (SpSkillType Type, int Price) old))
            {
                continue;
            }
            string current = ProgressCatalog.IdOf(old.Type);
            int price = ProgressCatalog.Find(current)?.UnlockPrice ?? 0;
            if (price == 0 || unlocked.Contains(current))
            {
                refund += old.Price;
                continue;
            }
            unlocked.Add(current);
            refund += Math.Max(0, old.Price - price);
        }
        return progress with { Unlocked = unlocked, Cores = progress.Cores + refund };
    }
}
