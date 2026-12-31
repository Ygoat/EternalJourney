namespace EternalJourney.Battle.Domain;

using EternalJourney.Cores.Models.Weapon;
using Godot;

/// <summary>
/// 敵の撃破によらない爆発の要求（分裂爆発・スキルの爆撃など）
/// </summary>
/// <param name="Position">爆心</param>
/// <param name="Radius">半径（px）</param>
/// <param name="Damage">爆心でのダメージ</param>
/// <param name="Heavy">大技の爆発か（大きく見せ、画面を揺らして音も鳴らす）</param>
/// <param name="Source">起こした武器（スキルなどは null）</param>
/// <param name="Kind">ダメージの種類</param>
public readonly record struct BlastRequest(Vector2 Position, float Radius, float Damage, bool Heavy = false, WeaponSource? Source = null,
    DamageKind Kind = DamageKind.Explosion);
