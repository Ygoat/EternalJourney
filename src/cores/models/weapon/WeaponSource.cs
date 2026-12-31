namespace EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 船のどの武器による攻撃か（ダメージの内訳と、状態異常の蓄積に使う）
/// </summary>
/// <param name="Type">武器の種類</param>
/// <param name="Slot">武器枠の番号（銃座が先、追加砲塔が後）</param>
/// <param name="Power">船に積んだときの威力の倍率（状態異常の威力にも掛ける）</param>
/// <param name="Gain">状態異常の溜まる量の倍率（威力を抑えた攻撃では、溜まる量も抑える）</param>
/// <param name="BySkill">スキルで出た武器か（僚機。砲台の強化は受けず、ダメージはスキルとして数える）</param>
public readonly record struct WeaponSource(WeaponType Type, int Slot, float Power = 1f, float Gain = 1f, bool BySkill = false)
{
    /// <summary>
    /// 威力を抑えた攻撃（増えた射線・枝・分裂した爆発など）の出どころ
    /// </summary>
    /// <param name="rate">元の攻撃に対する威力の割合</param>
    public WeaponSource Scaled(float rate) => this with { Gain = Gain * rate };
}

/// <summary>
/// 銃座の乗員が操作しない、補助の武器（僚機・追加砲塔）の設定
/// </summary>
/// <param name="Slot">武器枠の番号</param>
/// <param name="Rate">元の武器に対する威力の割合</param>
/// <param name="BySkill">スキルで出た武器か</param>
public sealed record AuxiliaryWeapon(int Slot, float Rate, bool BySkill);
