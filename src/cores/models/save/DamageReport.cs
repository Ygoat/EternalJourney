namespace EternalJourney.Cores.Models.Save;

using System.Collections.Generic;

/// <summary>
/// 1試合に与えたダメージの内訳のうち1行分
/// </summary>
/// <param name="Name">武器などの名前</param>
/// <param name="IconPath">絵（ないものは空）</param>
/// <param name="Damage">与えたダメージの合計（倒しきった後の余りは含まない）</param>
/// <param name="IsWeapon">武器が直接与えたものか（毒・誘爆・SP は false）</param>
public sealed record DamageShare(string Name, string IconPath, float Damage, bool IsWeapon);

/// <summary>
/// 1試合に与えたダメージの内訳（多い順）
/// </summary>
/// <param name="Shares">内訳</param>
/// <param name="SynergyCount">相乗効果が起きた回数</param>
/// <param name="SynergyDamage">相乗効果で上乗せされたダメージ</param>
public sealed record DamageReport(IReadOnlyList<DamageShare> Shares, int SynergyCount, float SynergyDamage);
