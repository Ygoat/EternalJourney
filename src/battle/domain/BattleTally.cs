namespace EternalJourney.Battle.Domain;

using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;

/// <summary>
/// 1試合の間に会ったもの・起こしたことの数え役（図鑑と実績の元になる）
/// </summary>
public class BattleTally
{
    private readonly Dictionary<string, int> _counts = new();

    /// <summary>
    /// 倒した敵を数える（ボスとボスの部位は、種類を持たないので数えない）
    /// </summary>
    public void EnemyDestroyed(IBaseEnemy enemy)
    {
        if (enemy.Species is EnemyKind kind)
        {
            Add(CodexCatalog.IdOf(kind), 1);
        }
    }

    /// <summary>
    /// ボスに会った（倒せなくても図鑑には載る）
    /// </summary>
    public void BossMet(BossKind boss) => Add(CodexCatalog.IdOf(boss), 0);

    public void BossDefeated(BossKind boss) => Add(CodexCatalog.IdOf(boss), 1);

    public void SynergyTriggered(SynergyType synergy) => Add(CodexCatalog.IdOf(synergy), 1);

    /// <summary>
    /// 取ったカードも含めた、この試合の記録
    /// </summary>
    public IReadOnlyDictionary<string, int> With(IReadOnlyList<AcquiredCard> cards)
    {
        var counts = new Dictionary<string, int>(_counts);
        foreach (IGrouping<ResearchCardType, AcquiredCard> group in cards.GroupBy(card => card.Type))
        {
            counts[CodexCatalog.IdOf(group.Key)] = group.Sum(card => card.Count);
        }
        return counts;
    }

    private void Add(string id, int count) => _counts[id] = _counts.GetValueOrDefault(id) + count;
}
