namespace EternalJourney.Cores.Models.Skill;

/// <summary>
/// スキル種別（セーブには名前で残すので、名前は変えない。前の版の名前は LegacySkills が今のものに読み替える）
/// </summary>
public enum SkillType
{
    None = 0,

    // 攻撃

    /// <summary>速射</summary>
    RapidFire,

    /// <summary>強撃</summary>
    PowerShot,

    /// <summary>会心</summary>
    Critical,

    /// <summary>高速弾</summary>
    SwiftShot,

    /// <summary>展開</summary>
    Extend,

    // 状態異常

    /// <summary>増幅</summary>
    Amplify,

    /// <summary>追撃</summary>
    Pursuit,

    /// <summary>起爆</summary>
    Ignite,

    /// <summary>固着</summary>
    Hold,

    /// <summary>拡散</summary>
    Scatter,

    // 援護

    /// <summary>斉射</summary>
    Salvo,

    /// <summary>爆撃</summary>
    Bombard,

    /// <summary>旋光</summary>
    Sweep,

    /// <summary>僚機</summary>
    Wingmen,

    /// <summary>防衛機</summary>
    Sentry,

    /// <summary>報復</summary>
    Retaliate,

    // 守り・支援

    /// <summary>堅守</summary>
    Guard,

    /// <summary>再生</summary>
    Regenerate,

    /// <summary>回収</summary>
    Salvage,

    /// <summary>鈍化</summary>
    Slowdown,

    /// <summary>増幅バリケード</summary>
    Barricade,

    /// <summary>吸命</summary>
    Drain,

    /// <summary>外殻</summary>
    Shell,
}

/// <summary>
/// スキルの分類（選択画面のタブ）
/// </summary>
public enum SkillGroup
{
    Attack,
    Status,
    Assist,
    Support,
}
