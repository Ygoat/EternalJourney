namespace EternalJourney.Battle.Domain;

using Godot;

/// <summary>
/// 敵の撃破によらない爆発の要求（分裂爆発など）
/// </summary>
/// <param name="Position">爆心</param>
/// <param name="Radius">半径（px）</param>
/// <param name="Damage">爆心でのダメージ</param>
/// <param name="Heavy">大技の爆発か（大きく見せ、画面を揺らして音も鳴らす）</param>
public readonly record struct BlastRequest(Vector2 Position, float Radius, float Damage, bool Heavy = false);
