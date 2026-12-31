namespace EternalJourney.Weapon.Base;

using System;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using Godot;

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
    /// 持ち主ごとの威力の倍率（敵も同じ武器シーンを使うので、船の武器は積むときに、ボスの砲はシーンで決める）
    /// </summary>
    float MountAtkMultiplier { get; set; }

    /// <summary>
    /// 船に積んだ武器の種類（効果音の区別に使う。敵の武器では使わない）
    /// </summary>
    WeaponType MountedType { get; set; }

    /// <summary>
    /// 補助の武器としての設定（銃座の武器と敵の武器は null）
    /// </summary>
    AuxiliaryWeapon? Auxiliary { get; set; }

    /// <summary>
    /// 攻撃の有効・無効を切り替える（無効の間は索敵せず、射撃しない）
    /// </summary>
    void SetActive(bool active);
}

/// <summary>
/// 船の銃座に搭載できる武器の拡張
/// </summary>
public static class StationWeaponExtensions
{
    /// <summary>
    /// この武器による攻撃の出どころ（敵の武器なら null）
    /// </summary>
    public static WeaponSource? Source(this IStationWeapon weapon)
    {
        int slot = weapon.SlotIndex();
        if (slot < 0)
        {
            return null;
        }
        // 状態異常の威力には、武器ごとの調整値を除いた、強化の分だけを掛ける
        float power = weapon.MountAtkMultiplier / WeaponCatalog.Get(weapon.MountedType).AtkMultiplier;
        return weapon.Auxiliary is AuxiliaryWeapon auxiliary
            // 僚機は元の砲台と武器枠を共有するので、枠に残る威力は元の砲台とそろえる
            ? new WeaponSource(weapon.MountedType, slot, auxiliary.BySkill ? power / auxiliary.Rate : power, auxiliary.Rate, auxiliary.BySkill)
            : new WeaponSource(weapon.MountedType, slot, power);
    }

    /// <summary>
    /// 武器枠の番号（敵の武器なら負の値）
    /// </summary>
    public static int SlotIndex(this IStationWeapon weapon) => weapon.Auxiliary?.Slot ?? weapon.StationIndex;

    /// <summary>
    /// 近さより先に狙う敵の決め方（属性のある船の武器だけが、掛け合わせになる敵を選ぶ。ほかは null）
    /// </summary>
    public static Func<Area2D, bool>? TargetPreference(this IStationWeapon weapon, StatusField status) =>
        weapon.SlotIndex() >= 0 && WeaponCatalog.Get(weapon.MountedType).Element is StatusElement element
            ? area => area is IBaseEnemy enemy && status.Invites(enemy.StatusHost, element)
            : null;
}
