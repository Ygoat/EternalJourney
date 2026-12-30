namespace EternalJourney.Battle.Domain;

using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using Godot;

/// <summary>
/// 敵の撃破によらない爆発の要求（分裂爆発など）と、相乗効果で倒した敵の破裂
/// </summary>
/// <param name="Position">爆心</param>
/// <param name="Radius">半径（px）</param>
/// <param name="Damage">爆心でのダメージ</param>
/// <param name="Heavy">大技の爆発か（大きく見せ、画面を揺らして音も鳴らす）</param>
/// <param name="Weapon">起こした武器（SP などは null）</param>
/// <param name="Kind">ダメージの種類</param>
/// <param name="Source">破裂した敵（自分には当てない）</param>
public readonly record struct BlastRequest(Vector2 Position, float Radius, float Damage, bool Heavy = false, WeaponType? Weapon = null,
    DamageKind Kind = DamageKind.Explosion, IBaseEnemy? Source = null);
