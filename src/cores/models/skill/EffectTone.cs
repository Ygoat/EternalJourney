namespace EternalJourney.Cores.Models.Skill;

/// <summary>
/// スキル・SPスキルの効果の系統（アイコンと衝撃波の色分けに使う）
/// </summary>
public enum EffectTone
{
    /// <summary>色を付けない</summary>
    None,

    /// <summary>攻撃力・会心</summary>
    Attack,

    /// <summary>発射速度・装填・射程</summary>
    Rapid,

    /// <summary>弾の速さ・追加で撃つ弾</summary>
    Bullet,

    /// <summary>光線</summary>
    Beam,

    /// <summary>爆発</summary>
    Blast,

    /// <summary>腐食と、状態異常全般</summary>
    Poison,

    /// <summary>凍結・鈍化</summary>
    Freeze,

    /// <summary>感電</summary>
    Spark,

    /// <summary>掌握と混乱</summary>
    Disrupt,

    /// <summary>防御</summary>
    Guard,

    /// <summary>回復</summary>
    Repair,

    /// <summary>スキルの発動</summary>
    Supply,
}

/// <summary>
/// 効果の系統の表示名
/// </summary>
public static class EffectTones
{
    /// <summary>
    /// 系統の表示名（アイコンと同じ色のタグに出す）
    /// </summary>
    public static string NameOf(EffectTone tone) => tone switch
    {
        EffectTone.Attack => "攻撃",
        EffectTone.Rapid => "連射",
        EffectTone.Bullet => "弾",
        EffectTone.Beam => "光線",
        EffectTone.Blast => "爆発",
        EffectTone.Poison => "異常",
        EffectTone.Freeze => "凍結",
        EffectTone.Spark => "感電",
        EffectTone.Disrupt => "妨害",
        EffectTone.Guard => "防御",
        EffectTone.Repair => "回復",
        EffectTone.Supply => "補給",
        _ => "",
    };
}
