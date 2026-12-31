namespace EternalJourney.Cores.Models.Research;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 研究カードの抽選
/// </summary>
public static class ResearchCardPicker
{
    /// <summary>
    /// 重みに従ってレアリティを1つ抽選する
    /// </summary>
    public static ResearchRarity DrawRarity(Random rng)
    {
        IReadOnlyList<float> weights = ResearchCardCatalog.RarityWeights;
        double roll = rng.NextDouble() * weights.Sum();
        for (int i = 0; i < weights.Count; i++)
        {
            roll -= weights[i];
            if (roll < 0)
            {
                return (ResearchRarity)i;
            }
        }
        return (ResearchRarity)(weights.Count - 1);
    }

    /// <summary>
    /// カードを count 枚抽選する。1回の抽選で同じ種類は出さない
    /// </summary>
    /// <param name="rng">乱数</param>
    /// <param name="count">枚数</param>
    /// <param name="works">今の装備で効くカードか（効くものを引ききるまで、効かないものは出さない。省くと区別しない）</param>
    public static IReadOnlyList<ResearchCard> Draw(Random rng, int count, Func<ResearchCardType, bool>? works = null)
    {
        // 効くカードかは引く前に決まるので、先に分けておく
        var useful = ResearchCardCatalog.All.Where(d => works?.Invoke(d.Type) ?? true).Select(d => d.Type).ToHashSet();
        var result = new List<ResearchCard>(count);
        var used = new HashSet<ResearchCardType>();
        while (result.Count < count)
        {
            bool exhausted = useful.IsSubsetOf(used);
            ResearchRarity rarity = DrawRarity(rng);
            List<ResearchCardDefinition> candidates = ResearchCardCatalog.All
                .Where(d => !used.Contains(d.Type) && d.MinRarity <= rarity && (exhausted || useful.Contains(d.Type)))
                .ToList();
            if (candidates.Count == 0)
            {
                // 候補がない場合（カード種類が枚数より少ない設定）は打ち切る
                if (ResearchCardCatalog.All.All(d => used.Contains(d.Type)))
                {
                    break;
                }
                continue;
            }
            ResearchCardDefinition def = candidates[rng.Next(candidates.Count)];
            used.Add(def.Type);
            result.Add(new ResearchCard(def.Type, rarity, def.Type == ResearchCardType.ExtraTurret ? DrawWeapon(rng) : null));
        }
        return result;
    }

    /// <summary>
    /// 追加砲塔の武器を引く（解放していない武器も出る）
    /// </summary>
    private static WeaponType DrawWeapon(Random rng) => WeaponCatalog.All[rng.Next(WeaponCatalog.All.Count)].Type;

    /// <summary>
    /// 今の装備で効くカードから count 枚抽選し、進化の条件を満たしていれば1枚を進化カードに替える
    /// </summary>
    /// <param name="rng">乱数</param>
    /// <param name="count">枚数</param>
    /// <param name="context">今の装備と、これまでの研究</param>
    public static IReadOnlyList<ResearchCard> Draw(Random rng, int count, ResearchContext context)
    {
        ResearchCard[] cards = Draw(rng, count, type => ResearchCardScorer.Works(type, context)).ToArray();
        if (cards.Length > 0 && EvolutionCatalog.Ready(context.Acquired ?? Array.Empty<AcquiredCard>(), context.Weapons) is EvolutionDefinition evolution)
        {
            cards[rng.Next(cards.Length)] = new ResearchCard(evolution.Type, ResearchRarity.Evolution);
        }
        return cards;
    }

    /// <summary>
    /// 今の装備と方針で一番点数の高いカードの番号を返す（同点ならレアリティが高いもの、次に左のもの。空なら -1）
    /// </summary>
    public static int BestIndex(IReadOnlyList<ResearchCard> cards, ResearchContext context)
    {
        int best = -1;
        float bestScore = 0f;
        for (int i = 0; i < cards.Count; i++)
        {
            float score = ResearchCardScorer.Score(cards[i], context);
            if (best < 0 || score > bestScore || (score == bestScore && cards[i].Rarity > cards[best].Rarity))
            {
                best = i;
                bestScore = score;
            }
        }
        return best;
    }
}
