namespace EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 船のどの武器による攻撃か（ダメージの内訳と、状態異常の蓄積に使う）
/// </summary>
/// <param name="Type">武器の種類</param>
/// <param name="Slot">銃座（武器枠）の番号</param>
/// <param name="Power">船に積んだときの威力の倍率（状態異常の威力にも掛ける）</param>
public readonly record struct WeaponSource(WeaponType Type, int Slot, float Power = 1f);
