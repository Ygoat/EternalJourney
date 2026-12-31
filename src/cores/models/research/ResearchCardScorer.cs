namespace EternalJourney.Cores.Models.Research;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// カードの良し悪しを決める状況（今の装備と、これまでの研究）
/// </summary>
/// <param name="Weapons">積んでいる武器（追加砲塔を含む）</param>
/// <param name="Skills">選んだスキル</param>
/// <param name="SpSkill">選んだSPスキル</param>
/// <param name="Bonus">これまでの研究の累計</param>
/// <param name="Policy">選ぶ方針</param>
/// <param name="Acquired">これまでに取ったカード（進化に近づくかの判定に使う。省くと考えない）</param>
public sealed record ResearchContext(
    IReadOnlyList<WeaponType> Weapons,
    IReadOnlyList<SkillType> Skills,
    SpSkillType SpSkill,
    ResearchBonus Bonus,
    ResearchPolicy Policy = ResearchPolicy.Balanced,
    IReadOnlyList<AcquiredCard>? Acquired = null)
{
    /// <summary>
    /// 研究で増やした追加砲塔の武器（取った順）
    /// </summary>
    public static IReadOnlyList<WeaponType> ExtraWeapons(IReadOnlyList<AcquiredCard> acquired) =>
        acquired.Where(card => card.Weapon != null).SelectMany(card => Enumerable.Repeat(card.Weapon!.Value, card.Count)).ToArray();

    /// <summary>
    /// 追加砲塔を置く場所が残っているか
    /// </summary>
    public bool HasTurretSpace => Acquired == null || ExtraWeapons(Acquired).Count < WeaponCatalog.MAX_EXTRA_TURRETS;
}

/// <summary>
/// 研究カードの点数付け。点数は「今の装備で、どれだけ強くなるか」のおおよその％で、効かないカードは 0 になる
/// </summary>
public static class ResearchCardScorer
{
    /// <summary>
    /// 方針に合うカードに掛ける倍率
    /// </summary>
    private const float FAVORED = 1.8f;

    /// <summary>
    /// 方針に合わないカードに掛ける倍率
    /// </summary>
    private const float UNFAVORED = 0.6f;

    /// <summary>
    /// 進化に近づくカードに掛ける倍率
    /// </summary>
    private const float ADVANCES_EVOLUTION = 1.6f;

    /// <summary>
    /// 進化カードの点数（武器の働きそのものが変わるので、効くならほかのどのカードより優先する）
    /// </summary>
    public const float EVOLUTION_SCORE = 1000f;

    /// <summary>
    /// カードの点数（0 以上。0 は今の装備では効かない）
    /// </summary>
    public static float Score(ResearchCard card, ResearchContext context) =>
        EvolutionCatalog.Find(card.Type) is EvolutionDefinition evolution
            ? EvolutionCatalog.Fits(evolution, context.Weapons) ? EVOLUTION_SCORE : 0f
            : Gain(card, context) * PolicyWeight(card.Type, context.Policy) * EvolutionWeight(card.Type, context);

    /// <summary>
    /// 今の装備で効く種類か（一番高いレアリティでも点数が 0 なら、効かない）
    /// </summary>
    public static bool Works(ResearchCardType type, ResearchContext context) =>
        Score(new ResearchCard(type, ResearchRarity.Legendary), context) > 0f;

    private static float EvolutionWeight(ResearchCardType type, ResearchContext context) =>
        context.Acquired != null && EvolutionCatalog.Advances(type, context.Acquired, context.Weapons) ? ADVANCES_EVOLUTION : 1f;

    private static float Gain(ResearchCard card, ResearchContext context)
    {
        ResearchBonus now = context.Bonus;
        ResearchBonus next = now.Apply(card);
        // 短縮は下限があるので、実際に短くなった分だけを数える
        return card.Type switch
        {
            ResearchCardType.AtkUp => Percent((1f + next.AtkRate) / (1f + now.AtkRate)),
            ResearchCardType.FireRateUp =>
                Percent(now.FireIntervalMultiplier / next.FireIntervalMultiplier) * Fit(context, FireRateFit),
            ResearchCardType.MultiShot => Fit(context, weapon => LineGain(weapon, now, next)),
            ResearchCardType.PierceUp => (next.PierceBonus - now.PierceBonus) * 14f * Fit(context, PierceFit),
            ResearchCardType.BulletSizeUp => Percent(1f + next.BulletSizeRate - now.BulletSizeRate) * 0.35f * Fit(context, UsesBullets),
            ResearchCardType.ReachUp => Percent(next.ReachMultiplier / now.ReachMultiplier) * 0.7f * Fit(context, ReachFit),
            ResearchCardType.ReloadUp =>
                Percent(now.LockTimeMultiplier / next.LockTimeMultiplier) * 0.6f * Fit(context, LockFit),
            ResearchCardType.ShipDefUp => (next.ShipDef - now.ShipDef) * 1.6f,
            ResearchCardType.ShipMaxHpUp => (next.ShipMaxHp - now.ShipMaxHp) * 0.18f,
            ResearchCardType.HealUp => context.Skills.Any(skill => Of(skill)?.Heals == true) ? Percent(1f + next.HealRate - now.HealRate) * 0.7f : 0f,
            ResearchCardType.CooldownDown =>
                context.Skills.Count > 0 ? Percent(now.CooldownMultiplier / next.CooldownMultiplier) : 0f,
            ResearchCardType.BuffDurationUp =>
                (next.BuffDuration - now.BuffDuration) * 7f * Share(context.Skills, skill => Of(skill)?.CanExtend == true),
            ResearchCardType.SpGainUp => Percent(1f + next.SpGainRate - now.SpGainRate) * 0.5f,
            ResearchCardType.SpDamageUp =>
                SpSkillCatalog.Get(context.SpSkill).Damage > 0f ? Percent(1f + next.SpDamageRate - now.SpDamageRate) * 0.25f : 0f,
            ResearchCardType.ScrapRangeUp => Percent(1f + next.ScrapRangeRate - now.ScrapRangeRate) * 0.3f,
            ResearchCardType.ScrapGainUp => Percent(1f + next.ScrapGainRate - now.ScrapGainRate) * 0.8f,
            ResearchCardType.CritUp => Percent(1f + next.CritRate - now.CritRate),
            ResearchCardType.BossDamageUp => Percent(1f + next.BossDamageRate - now.BossDamageRate) * 0.35f,
            ResearchCardType.BlastRadiusUp =>
                Percent(1f + next.BlastRadiusRate - now.BlastRadiusRate) * 0.8f * Fit(context, w => w.Kind == WeaponKind.Explosion ? 1f : 0f),
            ResearchCardType.PoisonUp =>
                Percent(1f + next.StatusPowerRate - now.StatusPowerRate) * 0.2f * Fit(context, StatusPowerFit),
            ResearchCardType.StatusDurationUp =>
                Percent(1f + next.StatusGainRate - now.StatusGainRate) * 0.4f * Fit(context, w => w.Element == null ? 0f : 1f),
            ResearchCardType.ChainBlastUp => Percent(1f + next.ChainBlastRate - now.ChainBlastRate) * 0.12f,
            ResearchCardType.KillHealUp => (next.RepairDropRate - now.RepairDropRate) * 200f,
            ResearchCardType.LastStand => Percent(1f + next.LastStandRate - now.LastStandRate) * 0.3f,
            // 4門のうえに1門増えたときの伸び。属性が違えば掛け合わせが起きやすくなるので、少し高く見る
            ResearchCardType.ExtraTurret => context.HasTurretSpace
                ? ResearchCardCatalog.Get(card.Type).ValueOf(card.Rarity) * 0.4f * (AddsElement(card.Weapon, context) ? 1.3f : 1f) : 0f,
            ResearchCardType.Escort => (EscortSquad.For(next).Total - EscortSquad.For(now).Total) * 6f,
            ResearchCardType.BladeRing => (next.BladeAtk - now.BladeAtk) * 11f,
            ResearchCardType.GrowingShot => Percent(1f + next.ShotGrowthRate - now.ShotGrowthRate) * 0.5f * Fit(context, UsesBullets),
            ResearchCardType.CloneShot => Percent(1f + next.ShotCloneRate - now.ShotCloneRate) * 0.6f * Fit(context, CloneFit),
            _ => 0f,
        };
    }

    /// <summary>
    /// まだ積んでいない属性の武器か
    /// </summary>
    private static bool AddsElement(WeaponType? weapon, ResearchContext context) =>
        weapon is WeaponType type && WeaponCatalog.Get(type).Element is StatusElement element
            && context.Weapons.All(other => WeaponCatalog.Get(other).Element != element);

    /// <summary>
    /// 何体も貫く弾は、そのたびに分身が生まれる
    /// </summary>
    private static float CloneFit(WeaponDefinition weapon) => UsesBullets(weapon) * (weapon.Has(WeaponEffect.Pierce) ? 1.4f : 1f);

    /// <summary>
    /// 状態異常のダメージが効く度合い（腐食と燃焼はそれ自体がダメージになり、ほかは掛け合わせで効く）
    /// </summary>
    private static float StatusPowerFit(WeaponDefinition weapon) => weapon.Element switch
    {
        StatusElement.Corrosion or StatusElement.Burn => 1f,
        null or StatusElement.Control => 0f,
        _ => 0.3f,
    };

    private static SkillDefinition? Of(SkillType type) => type == SkillType.None ? null : SkillCatalog.Get(type);

    private static float PolicyWeight(ResearchCardType type, ResearchPolicy policy)
    {
        if (policy == ResearchPolicy.Balanced)
        {
            return 1f;
        }
        bool attack = type is ResearchCardType.AtkUp or ResearchCardType.FireRateUp or ResearchCardType.MultiShot
            or ResearchCardType.PierceUp or ResearchCardType.BulletSizeUp or ResearchCardType.ReachUp
            or ResearchCardType.ReloadUp or ResearchCardType.SpDamageUp or ResearchCardType.CritUp
            or ResearchCardType.BossDamageUp or ResearchCardType.BlastRadiusUp or ResearchCardType.PoisonUp
            or ResearchCardType.ChainBlastUp or ResearchCardType.LastStand
            or ResearchCardType.ExtraTurret or ResearchCardType.Escort or ResearchCardType.BladeRing
            or ResearchCardType.GrowingShot or ResearchCardType.CloneShot;
        bool defense = type is ResearchCardType.ShipDefUp or ResearchCardType.ShipMaxHpUp or ResearchCardType.HealUp
            or ResearchCardType.KillHealUp;
        if (!attack && !defense)
        {
            // 冷却短縮・SP効率などはどちらの方針でも中くらいに扱う
            return 1f;
        }
        return attack == (policy == ResearchPolicy.Attack) ? FAVORED : UNFAVORED;
    }

    /// <summary>
    /// 倍率を増加分の％に直す（1.2 → 20）
    /// </summary>
    private static float Percent(float ratio) => Math.Max(0f, (ratio - 1f) * 100f);

    /// <summary>
    /// 積んでいる武器全体で、カードがどれだけ効くか（0〜1 の平均）
    /// </summary>
    private static float Fit(ResearchContext context, Func<WeaponDefinition, float> fit) =>
        context.Weapons.Count == 0 ? 0f : context.Weapons.Average(type => fit(WeaponCatalog.Get(type)));

    private static float Share<T>(IReadOnlyList<T> items, Func<T, bool> match) =>
        items.Count == 0 ? 0f : items.Count(match) / (float)items.Count;

    /// <summary>
    /// 弾を撃つ武器か（照射・放射の武器は弾を持たない）
    /// </summary>
    private static float UsesBullets(WeaponDefinition weapon) => weapon.Kind is WeaponKind.Bullet or WeaponKind.Explosion ? 1f : 0f;

    /// <summary>
    /// 溜める武器は溜めの時間で撃つ速さが決まるので、連射強化はほとんど効かない
    /// </summary>
    private static float FireRateFit(WeaponDefinition weapon) => weapon.TraitType == WeaponTraitType.Charge ? 0.1f : 0.8f;

    /// <summary>
    /// 射線が増えるか強くなった分の、火力の伸び（％）
    /// </summary>
    private static float LineGain(WeaponDefinition weapon, ResearchBonus now, ResearchBonus next)
    {
        int native = weapon.Spec.Pellets;
        return ShotLines.Affects(weapon)
            ? Percent(ShotLines.For(next, native).DamageScale(native) / ShotLines.For(now, native).DamageScale(native)) : 0f;
    }

    /// <summary>
    /// もともと貫く弾と、最初の敵で爆発しなくなる爆発弾は、どちらも得が小さい
    /// </summary>
    private static float PierceFit(WeaponDefinition weapon) =>
        weapon.Kind != WeaponKind.Bullet ? 0f : weapon.Has(WeaponEffect.Pierce) ? 0.15f : 1f;

    private static float ReachFit(WeaponDefinition weapon) => weapon.Kind is WeaponKind.Laser or WeaponKind.Flame ? 1f : 0f;

    /// <summary>
    /// 撃てない時間があるのは、リロード・オーバーヒート・チャージの武器（バッテリーは充電の速さで決まるので効かない）
    /// </summary>
    private static float LockFit(WeaponDefinition weapon) => weapon.TraitType switch
    {
        WeaponTraitType.Charge => 1.5f,
        WeaponTraitType.Reload => 0.6f,
        WeaponTraitType.Overheat => 0.3f,
        _ => 0f,
    };
}
