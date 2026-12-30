namespace EternalJourney.BattleUI.State;

using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using Godot;
using Shouldly;

public class BattleUILogicAcquiredCardsTest : TestClass
{
    public BattleUILogicAcquiredCardsTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 同じ種類は1つのアイコンにまとめ、いちばん高いレアリティの色と、2枚目からの枚数を出す
    /// </summary>
    [Test]
    public void IconsMergeTheSameTypeInOrder()
    {
        using var repo = new BattleRepo();
        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.AtkUp, ResearchRarity.Common));
        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.HealUp, ResearchRarity.Common));
        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.AtkUp, ResearchRarity.Epic));

        BattleUILogic.ToIcons(repo.AcquiredCards.Value).ShouldBe(new[]
        {
            new BattleUILogic.AcquiredCardIcon(ResearchCardCatalog.IconOf(ResearchCardType.AtkUp), "2", ResearchRarity.Epic),
            new BattleUILogic.AcquiredCardIcon(ResearchCardCatalog.IconOf(ResearchCardType.HealUp), "", ResearchRarity.Common),
        });
        // 説明はアイコンと同じ順に並ぶ
        BattleUILogic.ToDetails(repo.AcquiredCards.Value).Select(entry => entry.IconPath)
            .ShouldBe(BattleUILogic.ToIcons(repo.AcquiredCards.Value).Select(icon => icon.IconPath));
        BattleUILogic.ToIcons(System.Array.Empty<AcquiredCard>()).ShouldBeEmpty();
    }

    /// <summary>
    /// アイコンだけで見分けるので、種類ごとに違う絵を割り当てる
    /// </summary>
    [Test]
    public void EveryCardHasItsOwnIcon() =>
        ResearchCardCatalog.All.Concat(ResearchCardCatalog.Evolutions).Select(card => card.IconPath).ShouldBeUnique();

    private static readonly string[] Breakdown = { "RARE +20% ×1", "COMMON +10% ×2" };

    /// <summary>
    /// 効果の説明は、レアリティをまたいで合計した値を出す
    /// </summary>
    [Test]
    public void InfoShowsTheTotalEffect()
    {
        AcquiredResearch item = AcquiredResearch.Merge(new[]
        {
            new AcquiredCard(ResearchCardType.AtkUp, ResearchRarity.Common, 2),
            new AcquiredCard(ResearchCardType.AtkUp, ResearchRarity.Rare, 1),
        }).Single();

        item.ToInfo().Tag.ShouldBe("×3");
        item.ToInfo().Body.ShouldBe("全ダメージ +40%");
        item.ToInfo().Stats.Select(stat => $"{stat.Label} {stat.Value}").ShouldBe(Breakdown);
    }
}
