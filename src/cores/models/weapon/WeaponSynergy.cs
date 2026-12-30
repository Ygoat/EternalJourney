namespace EternalJourney.Cores.Models.Weapon;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;

/// <summary>
/// 武器どうしの相乗効果の種類
/// </summary>
public enum SynergyType
{
    /// <summary>
    /// 粉砕: 止まっている敵への爆発が強くなる
    /// </summary>
    Shatter,

    /// <summary>
    /// 過熱: 毒を受けた敵へのレーザーが強くなる
    /// </summary>
    Overheat,

    /// <summary>
    /// 誘爆: 毒を受けた敵を倒すと、爆発の範囲が広がる
    /// </summary>
    Ignite,
}

/// <summary>
/// 相乗効果のルール（ダメージの種類と、敵に掛かっている状態異常の組み合わせで決まる）
/// </summary>
public static class WeaponSynergy
{
    /// <summary>
    /// 粉砕の威力の倍率
    /// </summary>
    public const float SHATTER_DAMAGE = 3f;

    /// <summary>
    /// ボスへの粉砕の威力の倍率
    /// </summary>
    public const float SHATTER_BOSS_DAMAGE = 1.8f;

    /// <summary>
    /// 過熱の威力の倍率
    /// </summary>
    public const float OVERHEAT_DAMAGE = 4f;

    /// <summary>
    /// ボスへの過熱の威力の倍率
    /// </summary>
    public const float OVERHEAT_BOSS_DAMAGE = 2.5f;

    /// <summary>
    /// 誘爆の爆発半径の倍率
    /// </summary>
    public const float IGNITE_RADIUS = 1.5f;

    /// <summary>
    /// 粉砕・過熱で倒した敵が破裂する半径（px）
    /// </summary>
    public const float BURST_RADIUS = 140f;

    /// <summary>
    /// 破裂の威力（倒れた敵の最大耐久に対する割合。硬い敵ほど大きく巻き込む）
    /// </summary>
    public const float BURST_DAMAGE_RATE = 1f;

    /// <summary>
    /// 倒した敵が破裂するか（ボスは専用の演出があるので破裂しない）
    /// </summary>
    public static bool Bursts(SynergyType? synergy, bool isBoss) => !isBoss && synergy is SynergyType.Shatter or SynergyType.Overheat;

    /// <summary>
    /// そのダメージで起きる相乗効果（なければ null）
    /// </summary>
    /// <param name="kind">ダメージの種類</param>
    /// <param name="stunned">敵が止まっているか</param>
    /// <param name="poisoned">敵が毒を受けているか</param>
    public static SynergyType? OnHit(DamageKind kind, bool stunned, bool poisoned) => kind switch
    {
        DamageKind.Explosion when stunned => SynergyType.Shatter,
        DamageKind.Laser when poisoned => SynergyType.Overheat,
        _ => null,
    };

    /// <summary>
    /// 相乗効果による威力の倍率
    /// </summary>
    public static float DamageMultiplier(SynergyType? synergy, bool isBoss) => synergy switch
    {
        SynergyType.Shatter => isBoss ? SHATTER_BOSS_DAMAGE : SHATTER_DAMAGE,
        SynergyType.Overheat => isBoss ? OVERHEAT_BOSS_DAMAGE : OVERHEAT_DAMAGE,
        _ => 1f,
    };

    /// <summary>
    /// 敵が倒れたときの爆発の半径（毒を受けていれば誘爆で広がる）
    /// </summary>
    public static float BlastRadius(float radius, bool poisoned) => poisoned ? radius * IGNITE_RADIUS : radius;

    /// <summary>
    /// 相乗効果の名前（戦闘中に出す短い文字）
    /// </summary>
    public static string NameOf(SynergyType type) => type switch
    {
        SynergyType.Shatter => "粉砕",
        SynergyType.Overheat => "過熱",
        SynergyType.Ignite => "誘爆",
        _ => "",
    };

    /// <summary>
    /// 説明に並べる相手の武器の数（多いときは残りを「など」にまとめる）
    /// </summary>
    private const int PARTNER_NAMES = 3;

    /// <summary>
    /// 敵を止める武器か
    /// </summary>
    public static bool Stuns(WeaponDefinition weapon) => weapon.Has(WeaponEffect.Stun);

    /// <summary>
    /// 敵に毒を与える武器か
    /// </summary>
    public static bool Poisons(WeaponDefinition weapon) => weapon.Has(WeaponEffect.Poison);

    /// <summary>
    /// 爆発する武器か
    /// </summary>
    public static bool Explodes(WeaponDefinition weapon) => weapon.Kind == WeaponKind.Explosion;

    /// <summary>
    /// レーザーの武器か
    /// </summary>
    public static bool IsLaser(WeaponDefinition weapon) => weapon.Kind == WeaponKind.Laser;

    /// <summary>
    /// 相乗効果の倍率の表示（誘爆は範囲の倍率。粉砕・過熱は倒した敵の破裂も添える）
    /// </summary>
    public static string RateText(SynergyType type) => type switch
    {
        SynergyType.Shatter => $"×{SHATTER_DAMAGE:0.#}＋破裂",
        SynergyType.Overheat => $"×{OVERHEAT_DAMAGE:0.#}＋破裂",
        SynergyType.Ignite => $"×{IGNITE_RADIUS:0.#}",
        _ => "",
    };

    /// <summary>
    /// 名前と倍率（「粉砕 爆発 ×3」のように、何が強くなるかを添える）
    /// </summary>
    public static string TagText(SynergyType type)
    {
        string target = type switch
        {
            SynergyType.Shatter => "爆発",
            SynergyType.Overheat => "レーザー",
            SynergyType.Ignite => "範囲",
            _ => "",
        };
        return $"{NameOf(type)} {target} {RateText(type)}";
    }

    /// <summary>
    /// 積んだ武器で起こせる相乗効果
    /// </summary>
    public static IReadOnlyList<SynergyType> Formed(IReadOnlyList<WeaponType> weapons)
    {
        WeaponDefinition[] defs = weapons.Select(WeaponCatalog.Get).ToArray();
        var formed = new List<SynergyType>();
        if (defs.Any(Stuns) && defs.Any(Explodes))
        {
            formed.Add(SynergyType.Shatter);
        }
        if (defs.Any(Poisons) && defs.Any(IsLaser))
        {
            formed.Add(SynergyType.Overheat);
        }
        if (defs.Any(Poisons))
        {
            formed.Add(SynergyType.Ignite);
        }
        return formed;
    }

    /// <summary>
    /// 積んだ武器の相手になる武器か（相手になるなら、起きる相乗効果。粉砕と過熱だけを見る）
    /// </summary>
    /// <param name="mounted">積んだ武器</param>
    /// <param name="candidate">これから積むかもしれない武器</param>
    public static SynergyType? PartnerOf(IReadOnlyList<WeaponType> mounted, WeaponDefinition candidate)
    {
        WeaponDefinition[] defs = mounted.Select(WeaponCatalog.Get).ToArray();
        if ((Explodes(candidate) && defs.Any(Stuns)) || (Stuns(candidate) && defs.Any(Explodes)))
        {
            return SynergyType.Shatter;
        }
        if ((IsLaser(candidate) && defs.Any(Poisons)) || (Poisons(candidate) && defs.Any(IsLaser)))
        {
            return SynergyType.Overheat;
        }
        return null;
    }

    /// <summary>
    /// 相性のよい武器の説明（なければ空）
    /// </summary>
    public static string PartnerText(WeaponType type)
    {
        WeaponDefinition weapon = WeaponCatalog.Get(type);
        var lines = new List<string>();
        if (Stuns(weapon))
        {
            lines.Add(Describe(type, Explodes, SynergyType.Shatter));
        }
        else if (Explodes(weapon))
        {
            lines.Add(Describe(type, Stuns, SynergyType.Shatter));
        }
        if (Poisons(weapon))
        {
            // 毒を与える武器は、相手がいなくても誘爆を起こせる
            lines.Add($"{Describe(type, IsLaser, SynergyType.Overheat)}・毒の敵を倒すと{NameOf(SynergyType.Ignite)}");
        }
        else if (IsLaser(weapon))
        {
            lines.Add(Describe(type, Poisons, SynergyType.Overheat));
        }
        return string.Join("\n", lines);
    }

    private static string Describe(WeaponType self, Func<WeaponDefinition, bool> isPartner, SynergyType synergy)
    {
        string[] names = WeaponCatalog.All.Where(w => w.Type != self && isPartner(w)).Select(w => w.Name).ToArray();
        string rest = names.Length > PARTNER_NAMES ? "など" : "";
        return $"相性: {string.Join("・", names.Take(PARTNER_NAMES))}{rest}（{NameOf(synergy)} {RateText(synergy)}）";
    }
}
