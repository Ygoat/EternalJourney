namespace EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 敵に与えるダメージの種類（効果音と、ダメージの内訳に使う）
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
    /// 倒れた敵の爆発の巻き込み
    /// </summary>
    ChainBlast,

    /// <summary>
    /// レーザー
    /// </summary>
    Laser,

    /// <summary>
    /// 放射（火炎・冷気）
    /// </summary>
    Spray,

    /// <summary>
    /// 状態異常と、その掛け合わせ
    /// </summary>
    Status,

    /// <summary>
    /// SPスキル
    /// </summary>
    Sp,
}
