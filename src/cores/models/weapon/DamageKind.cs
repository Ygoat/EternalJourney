namespace EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 敵に与えるダメージの種類（相乗効果の判定に使う）
/// </summary>
public enum DamageKind
{
    /// <summary>
    /// 弾の直撃
    /// </summary>
    Bullet,

    /// <summary>
    /// 爆発弾の爆発
    /// </summary>
    Explosion,

    /// <summary>
    /// 倒れた敵の爆発の巻き込み（武器ではないので、粉砕は起きない）
    /// </summary>
    ChainBlast,

    /// <summary>
    /// 粉砕・過熱で倒れた敵の破裂の巻き込み（相乗効果の上乗せとして数える。続けて粉砕は起きない）
    /// </summary>
    Burst,

    /// <summary>
    /// レーザー
    /// </summary>
    Laser,

    /// <summary>
    /// 放射（火炎・冷気）
    /// </summary>
    Spray,

    /// <summary>
    /// 毒
    /// </summary>
    Poison,

    /// <summary>
    /// SPスキル
    /// </summary>
    Sp,
}
