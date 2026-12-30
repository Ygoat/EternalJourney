namespace EternalJourney.Cores.Models.Research;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

public class EvolutionCatalogTest : TestClass
{
    public EvolutionCatalogTest(Node testScene) : base(testScene) { }

    private static AcquiredCard Card(ResearchCardType type, int count) => new(type, ResearchRarity.Common, count);

    [Test]
    public void EvolutionIsReadyAfterEnoughFamilyCards()
    {
        var weapons = new[] { WeaponType.Laser };
        var cards = new List<AcquiredCard>
        {
            Card(ResearchCardType.ReachUp, EvolutionCatalog.REQUIRED_CARDS - 1),
            Card(ResearchCardType.ShipDefUp, 9),
        };
        EvolutionCatalog.Ready(cards, weapons).ShouldBeNull();
        EvolutionCatalog.HintFor(ResearchCardType.AtkUp, cards, weapons)
            .ShouldBe($"進化 分岐レーザー {EvolutionCatalog.REQUIRED_CARDS}/{EvolutionCatalog.REQUIRED_CARDS}");
        EvolutionCatalog.HintFor(ResearchCardType.ShipDefUp, cards, weapons).ShouldBe("");

        cards.Add(Card(ResearchCardType.FireRateUp, 1));
        EvolutionCatalog.Ready(cards, weapons)!.Type.ShouldBe(ResearchCardType.BranchBeam);
        // 効く武器を積んでいなければ出ない
        EvolutionCatalog.Ready(cards, new[] { WeaponType.Normal })?.Type.ShouldNotBe(ResearchCardType.BranchBeam);

        // 一度取ったら、もう出ない
        cards.Add(new AcquiredCard(ResearchCardType.BranchBeam, ResearchRarity.Evolution, 1));
        EvolutionCatalog.Ready(cards, weapons).ShouldBeNull();
    }

    [Test]
    public void DrawAlwaysContainsTheReadyEvolutionAndAutoPicksIt()
    {
        var weapons = new[] { WeaponType.Explosion };
        var cards = new[] { Card(ResearchCardType.ReloadUp, EvolutionCatalog.REQUIRED_CARDS) };
        for (int seed = 0; seed < 30; seed++)
        {
            var ready = new ResearchContext(weapons, Array.Empty<SkillType>(), default, default, Acquired: cards);
            IReadOnlyList<ResearchCard> drawn = ResearchCardPicker.Draw(new Random(seed), 5, ready);
            drawn.Count.ShouldBe(5);
            drawn.Count(c => c.Type == ResearchCardType.SplitBlast).ShouldBe(1);
            var context = new ResearchContext(weapons, Array.Empty<SkillType>(), default, default, ResearchPolicy.Defense);
            drawn[ResearchCardPicker.BestIndex(drawn, context)].Type.ShouldBe(ResearchCardType.SplitBlast);
        }
        // 条件を満たしていなければ、普通の抽選には出ない
        ResearchCardPicker.Draw(new Random(1), 5, new ResearchContext(weapons, Array.Empty<SkillType>(), default, default)).ShouldAllBe(c => c.Rarity <= ResearchRarity.Legendary);
    }

    [Test]
    public void AutoPrefersCardsThatAdvanceAnEvolution()
    {
        var weapons = new[] { WeaponType.Laser };
        var card = new ResearchCard(ResearchCardType.ReachUp, ResearchRarity.Common);
        var context = new ResearchContext(weapons, Array.Empty<SkillType>(), default, default, ResearchPolicy.Balanced, Array.Empty<AcquiredCard>());
        float advancing = ResearchCardScorer.Score(card, context);
        // もう進化を取っていれば、普通の点数に戻る
        float after = ResearchCardScorer.Score(card, context with
        {
            Acquired = new[] { new AcquiredCard(ResearchCardType.BranchBeam, ResearchRarity.Evolution, 1) },
        });
        advancing.ShouldBeGreaterThan(after);
        after.ShouldBeGreaterThan(0f);
    }

    [Test]
    public void EveryEvolutionHasACardAndChangesTheBonus()
    {
        foreach (EvolutionDefinition evolution in EvolutionCatalog.All)
        {
            ResearchCardCatalog.Get(evolution.Type).Describe(ResearchRarity.Evolution).ShouldNotBeEmpty();
            ResearchBonus bonus = new ResearchBonus { AtkRate = 0.5f }.Apply(new ResearchCard(evolution.Type, ResearchRarity.Evolution));
            bonus.Has(evolution.Effect).ShouldBeTrue();
            bonus.AtkRate.ShouldBe(0.5f);
        }
        ResearchCardCatalog.All.ShouldAllBe(d => EvolutionCatalog.Find(d.Type) == null);
    }
}
