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
            Card(ResearchCardType.ReachUp, EvolutionCatalog.FIRST_CARDS - 1),
            Card(ResearchCardType.ShipDefUp, 9),
        };
        EvolutionCatalog.Ready(cards, weapons).ShouldBeNull();
        EvolutionCatalog.HintFor(ResearchCardType.AtkUp, cards, weapons)
            .ShouldBe($"進化 分岐レーザー Ⅰ {EvolutionCatalog.FIRST_CARDS}/{EvolutionCatalog.FIRST_CARDS}");
        EvolutionCatalog.HintFor(ResearchCardType.ShipDefUp, cards, weapons).ShouldBe("");

        cards.Add(Card(ResearchCardType.FireRateUp, 1));
        EvolutionCatalog.Ready(cards, weapons)!.Type.ShouldBe(ResearchCardType.BranchBeam);
        // 効く武器を積んでいなければ出ない
        EvolutionCatalog.Ready(cards, new[] { WeaponType.Normal })?.Type.ShouldNotBe(ResearchCardType.BranchBeam);

        // 取った後は、同じ系統を1枚足すごとに次の段階が出て、最後の段階で終わる
        for (int stage = 1; stage <= EvolutionCatalog.MAX_STAGE; stage++)
        {
            cards.Add(new AcquiredCard(ResearchCardType.BranchBeam, ResearchRarity.Evolution, 1));
            EvolutionCatalog.Ready(cards, weapons).ShouldBeNull();
            cards.Add(Card(ResearchCardType.ReachUp, EvolutionCatalog.CARDS_PER_STAGE));
            (EvolutionCatalog.Ready(cards, weapons)?.Type).ShouldBe(stage < EvolutionCatalog.MAX_STAGE ? ResearchCardType.BranchBeam : null);
        }
    }

    /// <summary>
    /// 段階が上がるほど、増える数と増えた分の威力が上がる
    /// </summary>
    [Test]
    public void EveryStageIsStrongerThanTheLast()
    {
        foreach (EvolutionDefinition evolution in EvolutionCatalog.All)
        {
            evolution.Steps.Count.ShouldBe(EvolutionCatalog.MAX_STAGE);
            EvolutionCatalog.StepOf(evolution.Effect, 0).ShouldBe(default);
            for (int stage = 2; stage <= EvolutionCatalog.MAX_STAGE; stage++)
            {
                EvolutionStep before = EvolutionCatalog.StepOf(evolution.Effect, stage - 1);
                EvolutionStep after = EvolutionCatalog.StepOf(evolution.Effect, stage);
                after.Amount.ShouldBeGreaterThan(before.Amount);
                after.Rate.ShouldBeGreaterThan(before.Rate);
                after.Rate.ShouldBeLessThanOrEqualTo(1f);
            }
        }
        // 射線は、本線を入れて 3本・5本・7本
        Enumerable.Range(1, 3).Select(stage => 1 + EvolutionCatalog.StepOf(Evolution.OmniShot, stage).Amount).ShouldBe(Lines);
        // 左右に同じだけ開く
        EvolutionCatalog.SideAngle(1).ShouldBe(-EvolutionCatalog.SideAngle(0));
        EvolutionCatalog.SideAngle(2).ShouldBe(EvolutionCatalog.SideAngle(0) * 2f, 0.001f);
    }

    private static readonly int[] Lines = { 3, 5, 7 };

    [Test]
    public void DrawAlwaysContainsTheReadyEvolutionAndAutoPicksIt()
    {
        var weapons = new[] { WeaponType.Explosion };
        var cards = new[] { Card(ResearchCardType.ReloadUp, EvolutionCatalog.FIRST_CARDS) };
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
        // 最後の段階まで進化していれば、普通の点数に戻る
        float after = ResearchCardScorer.Score(card, context with
        {
            Acquired = new[] { new AcquiredCard(ResearchCardType.BranchBeam, ResearchRarity.Evolution, EvolutionCatalog.MAX_STAGE) },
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
            bonus.StepOf(evolution.Effect).ShouldBe(evolution.Steps[0]);
            bonus.Apply(new ResearchCard(evolution.Type, ResearchRarity.Evolution)).StepOf(evolution.Effect).ShouldBe(evolution.Steps[1]);
            bonus.AtkRate.ShouldBe(0.5f);
        }
        ResearchCardCatalog.All.ShouldAllBe(d => EvolutionCatalog.Find(d.Type) == null);
    }
}
