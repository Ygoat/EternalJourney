namespace EternalJourney.Cores.Models.Research;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class ResearchBonusTest : TestClass
{
    public ResearchBonusTest(Node testScene) : base(testScene) { }

    [Test]
    public void AtkUpAccumulatesByRarity()
    {
        ResearchBonus bonus = new ResearchBonus()
            .Apply(new ResearchCard(ResearchCardType.AtkUp, ResearchRarity.Common))
            .Apply(new ResearchCard(ResearchCardType.AtkUp, ResearchRarity.Legendary));

        bonus.AtkRate.ShouldBe(0.7f, 0.0001f);
    }

    [Test]
    public void MultiShotCountsCardsAndPierceAddsUp()
    {
        ResearchBonus bonus = new ResearchBonus()
            .Apply(new ResearchCard(ResearchCardType.MultiShot, ResearchRarity.Legendary))
            .Apply(new ResearchCard(ResearchCardType.PierceUp, ResearchRarity.Rare));

        bonus.LineCards.ShouldBe(1);
        bonus.PierceBonus.ShouldBe(2);
    }

    [Test]
    public void CooldownMultiplierHasLowerBound()
    {
        ResearchBonus bonus = new();
        for (int i = 0; i < 5; i++)
        {
            bonus = bonus.Apply(new ResearchCard(ResearchCardType.CooldownDown, ResearchRarity.Legendary));
        }

        bonus.CooldownMultiplier.ShouldBe(ResearchBonus.MIN_INTERVAL_MULTIPLIER, 0.0001f);
    }

    [Test]
    public void FireIntervalMultiplierDecreases()
    {
        ResearchBonus bonus = new ResearchBonus()
            .Apply(new ResearchCard(ResearchCardType.FireRateUp, ResearchRarity.Epic));

        bonus.FireIntervalMultiplier.ShouldBe(0.75f, 0.0001f);
    }

    [Test]
    public void DefaultBonusHasNoEffect()
    {
        ResearchBonus bonus = new();

        bonus.FireIntervalMultiplier.ShouldBe(1f);
        bonus.CooldownMultiplier.ShouldBe(1f);
        bonus.ReachMultiplier.ShouldBe(1f);
        ShotLines.For(bonus, 1).ShouldBe(ShotLines.None);
    }

    [Test]
    public void NewCardsScaleBulletSizeReloadAndScrapRange()
    {
        ResearchBonus bonus = new ResearchBonus()
            .Apply(new ResearchCard(ResearchCardType.BulletSizeUp, ResearchRarity.Rare))
            .Apply(new ResearchCard(ResearchCardType.ReloadUp, ResearchRarity.Epic))
            .Apply(new ResearchCard(ResearchCardType.ScrapRangeUp, ResearchRarity.Common));

        bonus.BulletSizeMultiplier.ShouldBe(1.3f, 0.0001f);
        bonus.LockTimeMultiplier.ShouldBe(0.72f, 0.0001f);
        bonus.ScrapRangeMultiplier.ShouldBe(1.15f, 0.0001f);
    }

    [Test]
    public void ReloadReductionHasFloor()
    {
        ResearchBonus bonus = new();
        for (int i = 0; i < 5; i++)
        {
            bonus = bonus.Apply(new ResearchCard(ResearchCardType.ReloadUp, ResearchRarity.Legendary));
        }

        bonus.LockTimeMultiplier.ShouldBe(ResearchBonus.MIN_INTERVAL_MULTIPLIER, 0.0001f);
    }
}
