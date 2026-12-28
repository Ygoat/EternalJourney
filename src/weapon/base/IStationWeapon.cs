namespace EternalJourney.Weapon.Base;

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
}
