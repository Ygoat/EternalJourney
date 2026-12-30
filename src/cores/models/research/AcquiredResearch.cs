namespace EternalJourney.Cores.Models.Research;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Ui;

/// <summary>
/// 同じ種類の取得済みカードを、レアリティをまたいで1つにまとめたもの
/// </summary>
/// <param name="Card">カードの定義</param>
/// <param name="Cards">レアリティごとの取得数（取った順）</param>
public sealed record AcquiredResearch(ResearchCardDefinition Card, IReadOnlyList<AcquiredCard> Cards)
{
    /// <summary>
    /// 取った枚数の合計
    /// </summary>
    public int Count => Cards.Sum(card => card.Count);

    /// <summary>
    /// 取った中でいちばん高いレアリティ
    /// </summary>
    public ResearchRarity BestRarity => Cards.Max(card => card.Rarity);

    /// <summary>
    /// 何も取っていないときの案内
    /// </summary>
    public static readonly InfoEntry Guide = InfoEntry.Guide(
        "まだ研究していない", "スクラップを集めて研究すると、選んだカードの効果がここに並ぶ。");

    /// <summary>
    /// 取得済みカードを種類ごとにまとめる（初めて取った順）
    /// </summary>
    public static IReadOnlyList<AcquiredResearch> Merge(IReadOnlyList<AcquiredCard> cards) =>
        cards.GroupBy(card => card.Type).Select(group => new AcquiredResearch(ResearchCardCatalog.Get(group.Key), group.ToArray())).ToArray();

    /// <summary>
    /// 効果の合計（カードの効果量は足し算で積み重なる）
    /// </summary>
    public string DescribeTotal() => Card.Values.Length == 0
        ? Card.DescriptionFormat
        : string.Format(Card.DescriptionFormat, Cards.Sum(card => Card.ValueOf(card.Rarity) * card.Count));

    /// <summary>
    /// 一覧の説明（見出しに枚数、本文に効果の合計、下にレアリティごとの内訳）
    /// </summary>
    public InfoEntry ToInfo() => new(
        ResearchCardCatalog.TargetLabel(Card.Target),
        Card.Name,
        $"×{Count}",
        DescribeTotal(),
        Card.Values.Length == 0
            ? Array.Empty<InfoStat>()
            : Cards.OrderByDescending(card => card.Rarity)
                .Select(card => new InfoStat(card.Rarity.ToString().ToUpperInvariant(), $"{Card.DescribeValue(card.Rarity)} ×{card.Count}")).ToArray(),
        Card.IconPath);
}
