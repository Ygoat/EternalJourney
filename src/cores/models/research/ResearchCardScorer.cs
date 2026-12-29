namespace EternalJourney.Cores.Models.Research;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// カードの良し悪しを決める状況（今の装備と、これまでの研究）
/// </summary>
/// <param name="Weapons">積んでいる武器</param>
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
    IReadOnlyList<AcquiredCard>? Acquired = null);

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
            ResearchCardType.MultiShot => (next.ExtraShots - now.ExtraShots) * 80f * Fit(context, MultiShotFit),
            ResearchCardType.PierceUp => (next.PierceBonus - now.PierceBonus) * 14f * Fit(context, PierceFit),
            ResearchCardType.BulletSizeUp => Percent(1f + next.BulletSizeRate - now.BulletSizeRate) * 0.35f * Fit(context, UsesBullets),
            ResearchCardType.ReachUp => Percent(next.ReachMultiplier / now.ReachMultiplier) * 0.7f * Fit(context, ReachFit),
            ResearchCardType.ReloadUp =>
                Percent(now.LockTimeMultiplier / next.LockTimeMultiplier) * 0.6f * Fit(context, LockFit),
            ResearchCardType.ShipDefUp => (next.ShipDef - now.ShipDef) * 1.6f,
            ResearchCardType.ShipMaxHpUp => (next.ShipMaxHp - now.ShipMaxHp) * 0.18f,
            ResearchCardType.HealUp => context.Skills.Any(IsHeal) ? Percent(1f + next.HealRate - now.HealRate) * 0.7f : 0f,
            ResearchCardType.CooldownDown =>
                context.Skills.Count > 0 ? Percent(now.CooldownMultiplier / next.CooldownMultiplier) : 0f,
            ResearchCardType.BuffDurationUp =>
                (next.BuffDuration - now.BuffDuration) * 7f * Share(context.Skills, IsBuff),
            ResearchCardType.SpGainUp => Percent(1f + next.SpGainRate - now.SpGainRate) * 0.5f,
            ResearchCardType.SpDamageUp =>
                SpSkillCatalog.Get(context.SpSkill).Damage > 0f ? Percent(1f + next.SpDamageRate - now.SpDamageRate) * 0.25f : 0f,
            ResearchCardType.ScrapRangeUp => Percent(1f + next.ScrapRangeRate - now.ScrapRangeRate) * 0.3f,
            _ => 0f,
        };
    }

    private static float PolicyWeight(ResearchCardType type, ResearchPolicy policy)
    {
        if (policy == ResearchPolicy.Balanced)
        {
            return 1f;
        }
        bool attack = type is ResearchCardType.AtkUp or ResearchCardType.FireRateUp or ResearchCardType.MultiShot
            or ResearchCardType.PierceUp or ResearchCardType.BulletSizeUp or ResearchCardType.ReachUp
            or ResearchCardType.ReloadUp or ResearchCardType.SpDamageUp;
        bool defense = type is ResearchCardType.ShipDefUp or ResearchCardType.ShipMaxHpUp or ResearchCardType.HealUp;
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
    private static float Fit(ResearchContext context, Func<WeaponType, float> fit) =>
        context.Weapons.Count == 0 ? 0f : context.Weapons.Average(fit);

    private static float Share<T>(IReadOnlyList<T> items, Func<T, bool> match) =>
        items.Count == 0 ? 0f : items.Count(match) / (float)items.Count;

    private static float UsesBullets(WeaponType type) =>
        type is WeaponType.Normal or WeaponType.Penetrate or WeaponType.Explosion or WeaponType.Scatter ? 1f : 0f;

    /// <summary>
    /// 爆発弾は溜めの時間で撃つ速さが決まるので、連射強化はほとんど効かない
    /// </summary>
    private static float FireRateFit(WeaponType type) => type == WeaponType.Explosion ? 0.1f : 0.8f;

    /// <summary>
    /// 拡散弾はもともと5発撃つので、1発増えても伸びは小さい
    /// </summary>
    private static float MultiShotFit(WeaponType type) => type == WeaponType.Scatter ? 0.25f : UsesBullets(type);

    /// <summary>
    /// 貫通弾はもともと貫通し、爆発弾は最初の敵で爆発しなくなるので、どちらも得が小さい
    /// </summary>
    private static float PierceFit(WeaponType type) => type switch
    {
        WeaponType.Normal or WeaponType.Scatter => 1f,
        WeaponType.Penetrate => 0.15f,
        _ => 0f,
    };

    private static float ReachFit(WeaponType type) =>
        type is WeaponType.Laser or WeaponType.PiercingLaser or WeaponType.Flame or WeaponType.Cold ? 1f : 0f;

    /// <summary>
    /// 撃てない時間があるのは、リロード・オーバーヒート・チャージの武器（バッテリーは充電の速さで決まるので効かない）
    /// </summary>
    private static float LockFit(WeaponType type) => type switch
    {
        WeaponType.Explosion => 1.5f,
        WeaponType.Normal or WeaponType.Scatter => 0.6f,
        WeaponType.Flame or WeaponType.Cold => 0.3f,
        _ => 0f,
    };

    private static bool IsHeal(SkillType type) => type is SkillType.Heal or SkillType.Regen;

    /// <summary>
    /// 効果延長が効くスキルか（回復系の長さは延びない）
    /// </summary>
    private static bool IsBuff(SkillType type) => type != SkillType.None && !IsHeal(type);
}
