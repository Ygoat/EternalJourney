namespace EternalJourney.Weapon.Base;

using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 船の銃座に搭載できる武器
/// </summary>
public interface IStationWeapon
{
    /// <summary>
    /// 銃座番号（-1 はクルー不要＝敵の武器など）
    /// </summary>
    int StationIndex { get; set; }

    /// <summary>
    /// 船に積んだときの威力の倍率（敵も同じ武器シーンを使うので、船の武器だけを調整するための値）
    /// </summary>
    float MountAtkMultiplier { get; set; }

    /// <summary>
    /// 船に積んだ武器の種類（効果音の区別に使う。敵の武器では使わない）
    /// </summary>
    WeaponType MountedType { get; set; }

    /// <summary>
    /// 撃つのをやめる（船が撃墜された）
    /// </summary>
    void StandDown();
}
