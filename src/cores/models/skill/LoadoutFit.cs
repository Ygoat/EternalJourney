namespace EternalJourney.Cores.Models.Skill;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 積んでいる武器との相性
/// </summary>
public enum Fit
{
    /// <summary>
    /// ふつうに効く（武器を選ばない効果もこれ）
    /// </summary>
    Neutral,

    /// <summary>
    /// よく合う
    /// </summary>
    Good,

    /// <summary>
    /// 効かない
    /// </summary>
    Weak,
}

/// <summary>
/// スキル・SPスキルが、積んでいる武器に合うかの判定
/// </summary>
public static class LoadoutFit
{
    /// <summary>
    /// この数の武器に効けば「合う」とする
    /// </summary>
    private const int GOOD_WEAPONS = 2;

    /// <summary>
    /// スキルとの相性（武器をまだ選んでいなければ Neutral）
    /// </summary>
    public static Fit Of(SkillDefinition skill, IReadOnlyList<WeaponType> weapons) =>
        weapons.Count == 0 ? Fit.Neutral : OfBuff(skill.Buff, Definitions(weapons));

    /// <summary>
    /// SPスキルとの相性（武器をまだ選んでいなければ Neutral）。敵に掛ける状態異常や爆発が、武器と相乗効果を起こすなら「合う」
    /// </summary>
    public static Fit Of(SpSkillDefinition sp, IReadOnlyList<WeaponType> weapons)
    {
        if (weapons.Count == 0)
        {
            return Fit.Neutral;
        }
        IReadOnlyList<WeaponDefinition> defs = Definitions(weapons);
        bool synergy = (sp.Burst?.Poison == true && defs.Any(WeaponSynergy.IsLaser))
            || (sp.Burst?.Stun == true && defs.Any(WeaponSynergy.Explodes))
            || (sp.Barrage != null && defs.Any(WeaponSynergy.Stuns));
        if (synergy)
        {
            return Fit.Good;
        }
        Fit buff = OfBuff(sp.Buff, defs);
        // 衝撃波や爆発そのものは、武器によらず効く
        return buff == Fit.Weak && (sp.Damage > 0f || sp.Burst != null || sp.Heal > 0f) ? Fit.Neutral : buff;
    }

    private static WeaponDefinition[] Definitions(IReadOnlyList<WeaponType> weapons) => weapons.Select(WeaponCatalog.Get).ToArray();

    /// <summary>
    /// 効果ごとに、効く武器の数を数えて決める（武器を選ばない効果を含むなら、効かないことはない）
    /// </summary>
    private static Fit OfBuff(BattleBuff buff, IReadOnlyList<WeaponDefinition> weapons)
    {
        ResearchBonus bonus = buff.Bonus;
        var matches = new List<int>();
        int Count(Func<WeaponDefinition, bool> match) => weapons.Count(match);
        if (buff.BulletSpeed > 0f || buff.ArmorPierce > 0f || bonus.ExtraShots > 0 || bonus.PierceBonus > 0 || bonus.BulletSizeRate > 0f)
        {
            matches.Add(Count(Shoots));
        }
        if (bonus.ReachRate > 0f)
        {
            matches.Add(Count(w => w.Kind is WeaponKind.Laser or WeaponKind.Flame));
        }
        if (bonus.BlastRadiusRate > 0f)
        {
            matches.Add(Count(WeaponSynergy.Explodes));
        }
        if (bonus.LockTimeReduction > 0f)
        {
            matches.Add(Count(w => w.TraitType is WeaponTraitType.Reload or WeaponTraitType.Overheat or WeaponTraitType.Charge));
        }
        if (bonus.PoisonRate > 0f)
        {
            // 毒は1つの武器が掛ければ、その敵に効き続ける
            matches.Add(weapons.Any(WeaponSynergy.Poisons) ? GOOD_WEAPONS : 0);
        }
        if (bonus.Evolutions != Evolution.None)
        {
            matches.Add(Count(w => EvolutionCatalog.All.Any(e => bonus.Has(e.Effect) && e.Weapons.Contains(w.Type))));
        }
        if (bonus.ChainBlastRate > 0f && weapons.Any(WeaponSynergy.Poisons))
        {
            // 毒を受けた敵は「誘爆」で大きく爆発する
            matches.Add(GOOD_WEAPONS);
        }
        if (matches.Count == 0)
        {
            return Fit.Neutral;
        }
        bool everywhere = buff.ShipAtk > 0f || buff.WeaponAtk > 0f || buff.BulletAtk > 0f || buff.FireRate > 0f;
        int most = matches.Max();
        return most >= GOOD_WEAPONS ? Fit.Good : most == 0 && !everywhere ? Fit.Weak : Fit.Neutral;
    }

    private static bool Shoots(WeaponDefinition weapon) => weapon.Kind is WeaponKind.Bullet or WeaponKind.Explosion;
}
