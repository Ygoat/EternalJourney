namespace EternalJourney.Cores.Models.Research;

/// <summary>
/// Auto モードで研究カードを選ぶ方針
/// </summary>
public enum ResearchPolicy
{
    /// <summary>
    /// 効果の大きいものを偏りなく選ぶ
    /// </summary>
    Balanced,

    /// <summary>
    /// 攻撃に関わるカードを優先する
    /// </summary>
    Attack,

    /// <summary>
    /// 防御・回復に関わるカードを優先する
    /// </summary>
    Defense,
}
