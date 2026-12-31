namespace EternalJourney.Cores.Models.Research;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

public class ResearchCardPickerTest : TestClass
{
    public ResearchCardPickerTest(Node testScene) : base(testScene) { }

    [Test]
    public void DrawsRequestedNumberOfCards()
    {
        ResearchCardPicker.Draw(new Random(1), 5).Count.ShouldBe(5);
    }

    [Test]
    public void DrawDoesNotRepeatCardType()
    {
        var rng = new Random(2);
        for (int i = 0; i < 200; i++)
        {
            var cards = ResearchCardPicker.Draw(rng, 5);
            cards.Select(c => c.Type).Distinct().Count().ShouldBe(cards.Count);
        }
    }

    [Test]
    public void MultiShotAppearsOnlyAtRareOrAbove()
    {
        var rng = new Random(3);
        for (int i = 0; i < 2000; i++)
        {
            foreach (ResearchCard card in ResearchCardPicker.Draw(rng, 5).Where(c => c.Type == ResearchCardType.MultiShot))
            {
                ((int)card.Rarity).ShouldBeGreaterThanOrEqualTo((int)ResearchRarity.Rare);
            }
        }
    }

    private static ResearchContext Context(
        WeaponType weapon, SkillType skill = SkillType.PowerShot, ResearchPolicy policy = ResearchPolicy.Balanced,
        SpSkillType sp = SpSkillType.Annihilate, ResearchBonus bonus = default) =>
        new(new[] { weapon, weapon, weapon, weapon }, new[] { skill }, sp, bonus, policy);

    [Test]
    public void CardsWithoutEffectScoreZero()
    {
        float Score(ResearchCardType type, ResearchContext context) =>
            ResearchCardScorer.Score(new ResearchCard(type, ResearchRarity.Legendary), context);

        Score(ResearchCardType.ReachUp, Context(WeaponType.Normal)).ShouldBe(0f);
        Score(ResearchCardType.MultiShot, Context(WeaponType.Flame)).ShouldBe(0f);
        // 射線はレーザーにも増える
        Score(ResearchCardType.MultiShot, Context(WeaponType.Laser)).ShouldBeGreaterThan(0f);
        Score(ResearchCardType.PierceUp, Context(WeaponType.Flame)).ShouldBe(0f);
        Score(ResearchCardType.BulletSizeUp, Context(WeaponType.Cold)).ShouldBe(0f);
        Score(ResearchCardType.ReloadUp, Context(WeaponType.Penetrate)).ShouldBe(0f);
        Score(ResearchCardType.HealUp, Context(WeaponType.Normal, SkillType.Guard)).ShouldBe(0f);
        Score(ResearchCardType.BuffDurationUp, Context(WeaponType.Normal, SkillType.Regenerate)).ShouldBe(0f);
        Score(ResearchCardType.SpDamageUp, Context(WeaponType.Normal, sp: SpSkillType.Fortress)).ShouldBe(0f);
        // 短縮が下限に届いた後の連射強化は、もう効かない
        Score(ResearchCardType.FireRateUp, Context(WeaponType.Normal, bonus: new ResearchBonus { FireIntervalReduction = 0.6f }))
            .ShouldBe(0f);
    }

    [Test]
    public void EveryCardHasEffectForSomeLoadout()
    {
        foreach (ResearchCardDefinition def in ResearchCardCatalog.All)
        {
            Enum.GetValues<WeaponType>().Any(w => new[] { SkillType.Regenerate, SkillType.PowerShot }.Any(s =>
                ResearchCardScorer.Score(new ResearchCard(def.Type, ResearchRarity.Epic), Context(w, s)) > 0f))
                .ShouldBeTrue(def.Name);
        }
    }

    [Test]
    public void BestIndexSkipsRareCardThatDoesNothing()
    {
        var cards = new[]
        {
            new ResearchCard(ResearchCardType.ReachUp, ResearchRarity.Legendary),
            new ResearchCard(ResearchCardType.AtkUp, ResearchRarity.Common),
        };
        ResearchCardPicker.BestIndex(cards, Context(WeaponType.Normal)).ShouldBe(1);
        ResearchCardPicker.BestIndex(cards, Context(WeaponType.Laser)).ShouldBe(0);
    }

    [Test]
    public void PolicyChangesChoice()
    {
        var cards = new[]
        {
            new ResearchCard(ResearchCardType.AtkUp, ResearchRarity.Rare),
            new ResearchCard(ResearchCardType.ShipDefUp, ResearchRarity.Rare),
        };
        ResearchCardPicker.BestIndex(cards, Context(WeaponType.Normal, policy: ResearchPolicy.Attack)).ShouldBe(0);
        ResearchCardPicker.BestIndex(cards, Context(WeaponType.Normal, policy: ResearchPolicy.Defense)).ShouldBe(1);
    }

    [Test]
    public void BestIndexFallsBackToRarityWhenNothingWorks()
    {
        var cards = new[]
        {
            new ResearchCard(ResearchCardType.HealUp, ResearchRarity.Rare),
            new ResearchCard(ResearchCardType.PierceUp, ResearchRarity.Epic),
            new ResearchCard(ResearchCardType.BulletSizeUp, ResearchRarity.Epic),
        };
        ResearchCardPicker.BestIndex(cards, Context(WeaponType.Laser)).ShouldBe(1);
        ResearchCardPicker.BestIndex(Array.Empty<ResearchCard>(), Context(WeaponType.Laser)).ShouldBe(-1);
    }

    [Test]
    public void RarityDistributionFollowsWeights()
    {
        var rng = new Random(4);
        const int n = 20000;
        int[] counts = new int[4];
        for (int i = 0; i < n; i++)
        {
            counts[(int)ResearchCardPicker.DrawRarity(rng)]++;
        }
        ((float)counts[0] / n).ShouldBe(0.60f, 0.02f);
        ((float)counts[1] / n).ShouldBe(0.25f, 0.02f);
        ((float)counts[2] / n).ShouldBe(0.12f, 0.02f);
        ((float)counts[3] / n).ShouldBe(0.03f, 0.01f);
    }

    /// <summary>
    /// 今の装備で効くカードがある間は、効かないカードを引かない
    /// </summary>
    [Test]
    public void DrawOnlyOffersCardsThatWork()
    {
        var context = new ResearchContext(
            new[] { WeaponType.Normal }, new[] { SkillType.PowerShot }, SpSkillType.Annihilate, default);
        var rng = new Random(5);
        for (int i = 0; i < 200; i++)
        {
            var cards = ResearchCardPicker.Draw(rng, 3, context);
            cards.Count.ShouldBe(3);
            cards.ShouldAllBe(card => ResearchCardScorer.Works(card.Type, context));
            cards.ShouldNotContain(card => card.Type == ResearchCardType.ReachUp || card.Type == ResearchCardType.BlastRadiusUp);
        }
        // 効くものを引ききったら、枚数が減らないように残りから足す
        ResearchCardPicker.Draw(rng, 3, type => type == ResearchCardType.AtkUp).Count.ShouldBe(3);
    }
}
