namespace EternalJourney.Skills.State;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Skill;
using Godot;
using Shouldly;

public class SkillLogicTest : TestClass
{
    public SkillLogicTest(Node testScene) : base(testScene) { }

    private static SkillLogic Create(BattleRepo repo, SkillType type)
    {
        var logic = new SkillLogic();
        logic.Set<IBattleRepo>(repo);
        logic.Set(SkillCatalog.Get(type));
        logic.Start<SkillState.Inactive>();
        return logic;
    }

    [Test]
    public void ThirtySkillsInThreeEqualGroups()
    {
        SkillCatalog.All.Count.ShouldBe(30);
        SkillCatalog.All.Select(s => s.Name).Distinct().Count().ShouldBe(30);
        SkillCatalog.All.GroupBy(s => s.Group).ShouldAllBe(g => g.Count() == 10);
        foreach (SkillType type in Enum.GetValues<SkillType>().Where(t => t != SkillType.None))
        {
            SkillDefinition skill = SkillCatalog.Get(type);
            (skill.Buff.IsActive || skill.Instant != default).ShouldBeTrue(skill.Name);
            (skill.Buff.IsActive == skill.Duration > 0f).ShouldBeTrue(skill.Name);
        }
    }

    [Test]
    public void StacksUpToTheLimitAndFallsBackOneByOne()
    {
        using var repo = new BattleRepo();
        SkillLogic logic = Create(repo, SkillType.ShipAtkUp);
        for (int i = 0; i < 5; i++)
        {
            logic.Input(new SkillLogic.Input.Activate());
        }
        repo.Buff.ShipAtk.ShouldBe(0.9f, 0.001f);
        logic.Input(new SkillLogic.Input.Process(10.1f));
        repo.Buff.ShipAtk.ShouldBe(0.6f, 0.001f);
        logic.Input(new SkillLogic.Input.Process(10.1f));
        logic.Input(new SkillLogic.Input.Process(10.1f));
        repo.Buff.IsActive.ShouldBeFalse();
        logic.State.ShouldBeOfType<SkillState.Inactive>();
        logic.Dispose();
    }

    [Test]
    public void DifferentSkillsAddUpAndEndSeparately()
    {
        using var repo = new BattleRepo();
        SkillLogic attack = Create(repo, SkillType.ShipAtkUp);
        SkillLogic critical = Create(repo, SkillType.CriticalEye);
        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.CritUp, ResearchRarity.Rare));
        attack.Input(new SkillLogic.Input.Activate());
        critical.Input(new SkillLogic.Input.Activate());
        repo.Buff.ShipAtk.ShouldBe(0.3f, 0.001f);
        repo.Research.Value.CritRate.ShouldBe(0.25f, 0.001f);
        critical.Input(new SkillLogic.Input.Process(10.1f));
        // スキルが切れても、研究で得た分は残る
        repo.Research.Value.CritRate.ShouldBe(0.1f, 0.001f);
        repo.Buff.ShipAtk.ShouldBe(0.3f, 0.001f);
        attack.Dispose();
        critical.Dispose();
    }

    [Test]
    public void ResearchExtendsBuffsButNotShieldOrRegen()
    {
        using var repo = new BattleRepo();
        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.BuffDurationUp, ResearchRarity.Epic));
        SkillLogic attack = Create(repo, SkillType.ShipAtkUp);
        SkillLogic shield = Create(repo, SkillType.Shield);
        attack.Input(new SkillLogic.Input.Activate());
        shield.Input(new SkillLogic.Input.Activate());
        repo.ShipBarrier.Value.ShouldBeTrue();
        attack.Input(new SkillLogic.Input.Process(12f));
        shield.Input(new SkillLogic.Input.Process(12f));
        repo.Buff.ShipAtk.ShouldBe(0.3f, 0.001f);
        repo.ShipBarrier.Value.ShouldBeFalse();
        attack.Dispose();
        shield.Dispose();
    }

    [Test]
    public void InstantSkillsHealMissingHpAndChargeSp()
    {
        using var repo = new BattleRepo();
        float healed = 0f;
        repo.ShipHealRequested += amount => healed += amount;
        repo.NotifyShipHpChanged(400f, 1000f);
        SkillLogic repair = Create(repo, SkillType.EmergencyRepair);
        repair.Input(new SkillLogic.Input.Activate());
        healed.ShouldBe(360f, 0.01f);
        repair.State.ShouldBeOfType<SkillState.Inactive>();

        SkillLogic charge = Create(repo, SkillType.SpCharge);
        charge.Input(new SkillLogic.Input.Activate());
        repo.SpPercent.ShouldBe(12f, 0.01f);
        repair.Dispose();
        charge.Dispose();
    }
}
