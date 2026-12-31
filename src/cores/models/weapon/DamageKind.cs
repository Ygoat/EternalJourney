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

    /// <summary>
    /// スキルの援護（斉射・爆撃・僚機など）
    /// </summary>
    Skill,

    /// <summary>
    /// 研究で付いた味方（護衛機・刃輪）
    /// </summary>
    Escort,
}
