namespace EternalJourney.Cores.Models.Skill;

using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Status;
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
    public static Fit Of(SkillDefinition skill, IReadOnlyList<WeaponType> weapons)
    {
        if (weapons.Count == 0)
        {
            return Fit.Neutral;
        }
        WeaponDefinition[] defs = Definitions(weapons);
        return skill.Ignites ? OfReactions(defs) : OfBuff(skill.Buff, defs);
    }

    /// <summary>
    /// SPスキルとの相性（武器をまだ選んでいなければ Neutral）。敵に与える状態異常が、武器の属性と掛け合わせを起こすなら「合う」
    /// </summary>
    public static Fit Of(SpSkillDefinition sp, IReadOnlyList<WeaponType> weapons)
    {
        if (weapons.Count == 0)
        {
            return Fit.Neutral;
        }
        WeaponDefinition[] defs = Definitions(weapons);
        if (sp.Burst?.Forces is StatusElement forced)
        {
            return defs.Any(def => def.Element is StatusElement own && StatusReactions.Between(forced, own) != null) ? Fit.Good : Fit.Neutral;
        }
        return OfBuff(sp.Buff, defs);
    }

    private static WeaponDefinition[] Definitions(IReadOnlyList<WeaponType> weapons) => weapons.Select(WeaponCatalog.Get).ToArray();

    /// <summary>
    /// 効く武器の数で決める（武器を選ばない効果は Neutral）
    /// </summary>
    private static Fit OfBuff(BattleBuff buff, IReadOnlyList<WeaponDefinition> weapons)
    {
        if (buff.BulletSpeed > 0f)
        {
            return OfCount(weapons.Count(w => w.Kind is WeaponKind.Bullet or WeaponKind.Explosion));
        }
        if (buff.Bonus.LockTimeReduction > 0f)
        {
            return OfCount(weapons.Count(w => w.TraitType is WeaponTraitType.Reload or WeaponTraitType.Overheat or WeaponTraitType.Charge));
        }
        if (buff.GrantsControl)
        {
            // 属性のない武器も掌握を与えるので、効かないことはない
            return Elements(weapons) > 0 ? OfReactions(weapons) : Fit.Neutral;
        }
        return buff.Pursuit > 0f || buff.HoldsStatus || buff.Scatter > 0f ? OfReactions(weapons) : Fit.Neutral;
    }

    private static Fit OfCount(int matches) => matches >= GOOD_WEAPONS ? Fit.Good : matches == 0 ? Fit.Weak : Fit.Neutral;

    /// <summary>
    /// 状態異常を使う効果の相性（違う属性が2つあれば、掛け合わせも起きるのでよく合う）
    /// </summary>
    private static Fit OfReactions(IReadOnlyList<WeaponDefinition> weapons) => OfCount(Elements(weapons));

    private static int Elements(IReadOnlyList<WeaponDefinition> weapons) =>
        weapons.Select(w => w.Element).Where(element => element != null).Distinct().Count();
}
