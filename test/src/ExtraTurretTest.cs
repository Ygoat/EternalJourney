namespace EternalJourney.WeaponMount.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

/// <summary>
/// 研究の「追加砲塔」
/// </summary>
public class ExtraTurretTest : TestClass
{
    public ExtraTurretTest(Node testScene) : base(testScene) { }

    private static readonly WeaponType[] Weapons = { WeaponType.Normal, WeaponType.Normal, WeaponType.Laser, WeaponType.Laser };

    private static ResearchCard Card(WeaponType weapon, ResearchRarity rarity = ResearchRarity.Rare) =>
        new(ResearchCardType.ExtraTurret, rarity, weapon);

    /// <summary>
    /// カードを取るたびに、空いている場所へ1門ずつ増える。場所がなくなったら増えない
    /// </summary>
    [Test]
    public void EachCardFillsAFreePlace()
    {
        using var repo = new BattleRepo { Roll = () => 0.6 };
        using var gameRepo = new GameRepo();
        gameRepo.SetSelectedWeapons(Weapons);
        var logic = new WeaponMountLogic();
        logic.Set<IBattleRepo>(repo);
        logic.Set<IGameRepo>(gameRepo);
        using ProgressRepo progress = TestProgress.Fresh();
        logic.Set<IProgressRepo>(progress);
        var extras = new List<WeaponMountLogic.Output.MountExtra>();
        logic.Bind().OnOutput((in WeaponMountLogic.Output.MountExtra o) => extras.Add(o));
        logic.Start<WeaponMountState.Waiting>();
        repo.NotifyBattleStarted();

        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.AtkUp, ResearchRarity.Rare));
        extras.ShouldBeEmpty();
        for (int i = 0; i < WeaponCatalog.MAX_EXTRA_TURRETS + 1; i++)
        {
            repo.ApplyResearchCard(Card(WeaponType.Tesla));
        }
        extras.Count.ShouldBe(WeaponCatalog.MAX_EXTRA_TURRETS);
        extras.Select(extra => extra.Place).ShouldBeUnique();
        extras.Select(extra => extra.Auxiliary.Slot).ShouldAllBe(slot => slot >= WeaponCatalog.SLOT_COUNT);
        // 威力は、銃座に積んだときの半分
        extras[0].AtkMultiplier.ShouldBe(progress.WeaponAtkMultiplier(WeaponType.Tesla) * 0.5f, 0.001f);
        extras[0].Auxiliary.BySkill.ShouldBeFalse();
        logic.Dispose();
    }

    /// <summary>
    /// 武器の違う追加砲塔は、別のカードとして並ぶ
    /// </summary>
    [Test]
    public void DifferentWeaponsAreListedSeparately()
    {
        using var repo = new BattleRepo();
        repo.ApplyResearchCard(Card(WeaponType.Tesla));
        repo.ApplyResearchCard(Card(WeaponType.Toxic));
        repo.ApplyResearchCard(Card(WeaponType.Tesla));
        repo.AcquiredCards.Value.Count.ShouldBe(2);
        ResearchContext.ExtraWeapons(repo.AcquiredCards.Value).ShouldBe(new[] { WeaponType.Tesla, WeaponType.Tesla, WeaponType.Toxic });
    }

    /// <summary>
    /// 解放していない武器も含めて引く。場所がなくなったら、もう引かない
    /// </summary>
    [Test]
    public void DrawOffersAnyWeaponUntilThereIsNoSpace()
    {
        var context = new ResearchContext(Weapons, Array.Empty<SkillType>(), default, default, Acquired: Array.Empty<AcquiredCard>());
        var rng = new Random(2);
        WeaponType?[] drawn = Enumerable.Range(0, 3000).SelectMany(_ => ResearchCardPicker.Draw(rng, 3, context))
            .Where(card => card.Type == ResearchCardType.ExtraTurret).Select(card => card.Weapon).ToArray();
        drawn.ShouldAllBe(weapon => weapon != null);
        drawn.Distinct().Count().ShouldBe(WeaponCatalog.All.Count);

        var full = context with { Acquired = new[] { new AcquiredCard(ResearchCardType.ExtraTurret, ResearchRarity.Rare, WeaponCatalog.MAX_EXTRA_TURRETS, WeaponType.Tesla) } };
        Enumerable.Range(0, 300).SelectMany(_ => ResearchCardPicker.Draw(rng, 3, full)).ShouldAllBe(card => card.Type != ResearchCardType.ExtraTurret);
    }
}
