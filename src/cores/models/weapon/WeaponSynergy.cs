namespace EternalJourney.Cores.Models.Weapon;

using System.Collections.Generic;
using System.Linq;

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
    public const float SHATTER_DAMAGE = 2f;

    /// <summary>
    /// ボスへの粉砕の威力の倍率
    /// </summary>
    public const float SHATTER_BOSS_DAMAGE = 1.3f;

    /// <summary>
    /// 過熱の威力の倍率
    /// </summary>
    public const float OVERHEAT_DAMAGE = 1.5f;

    /// <summary>
    /// 誘爆の爆発半径の倍率
    /// </summary>
    public const float IGNITE_RADIUS = 1.5f;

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
        SynergyType.Overheat => OVERHEAT_DAMAGE,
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
    /// 敵を止める武器
    /// </summary>
    private static readonly WeaponType[] _stunning = { WeaponType.Penetrate, WeaponType.Cold };

    /// <summary>
    /// 敵に毒を与える武器
    /// </summary>
    private static readonly WeaponType[] _poisoning = { WeaponType.Normal, WeaponType.Flame };

    private static readonly WeaponType[] _explosives = { WeaponType.Explosion };

    private static readonly WeaponType[] _lasers = { WeaponType.Laser, WeaponType.PiercingLaser };

    /// <summary>
    /// 相性のよい武器の説明（なければ空）
    /// </summary>
    public static string PartnerText(WeaponType type)
    {
        if (_stunning.Contains(type))
        {
            return Describe(_explosives, SynergyType.Shatter);
        }
        if (_explosives.Contains(type))
        {
            return Describe(_stunning, SynergyType.Shatter);
        }
        if (_lasers.Contains(type))
        {
            return Describe(_poisoning, SynergyType.Overheat);
        }
        // 毒を与える武器は、相手がいなくても誘爆を起こせる
        return _poisoning.Contains(type)
            ? $"{Describe(_lasers, SynergyType.Overheat)}\n毒の敵を倒すと{NameOf(SynergyType.Ignite)}"
            : "";
    }

    private static string Describe(IEnumerable<WeaponType> partners, SynergyType synergy) =>
        $"相性: {string.Join("・", partners.Select(p => WeaponCatalog.Get(p).Name))}（{NameOf(synergy)}）";
}
