namespace EternalJourney.Skills.State;

using System;
using System.Collections.Generic;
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

    private static void Run(SkillLogic logic, float seconds)
    {
        for (int i = 0; i < Mathf.RoundToInt(seconds * 10f); i++)
        {
            logic.Input(new SkillLogic.Input.Process(0.1f));
        }
    }

    /// <summary>
    /// どのスキルも必ず何かが起き、待ち時間より先に切れる（切れ目なく掛け続けられるものはない）
    /// </summary>
    [Test]
    public void EverySkillDoesSomethingAndEndsBeforeItsCooldown()
    {
        SkillCatalog.All.Count.ShouldBe(23);
        SkillCatalog.All.Select(s => s.Name).Distinct().Count().ShouldBe(23);
        SkillCatalog.All.GroupBy(s => s.Group).ShouldAllBe(g => g.Count() >= 5);
        foreach (SkillType type in Enum.GetValues<SkillType>().Where(t => t != SkillType.None))
        {
            SkillDefinition skill = SkillCatalog.Get(type);
            (skill.Buff.IsActive || skill.Assists || skill.Ignites || skill.Shell > 0f).ShouldBeTrue(skill.Name);
            (!skill.Buff.IsActive || skill.Duration > 0f).ShouldBeTrue(skill.Name);
            skill.Duration.ShouldBeLessThan(skill.Cooldown, skill.Name);
        }
        // 援護は、強さの表がすべてそろっている
        SkillCatalog.All.Where(s => s.Group == SkillGroup.Assist).ShouldAllBe(s => s.Assists);
    }

    [Test]
    public void ActivatingAgainRunsItAfterTheCurrentOne()
    {
        using var repo = new BattleRepo();
        SkillLogic logic = Create(repo, SkillType.PowerShot);
        logic.Input(new SkillLogic.Input.Activate());
        logic.Input(new SkillLogic.Input.Activate());
        // 重ねても強くはならず、続けて発動する
        repo.Buff.Atk.ShouldBe(0.5f, 0.001f);
        Run(logic, 8.2f);
        repo.Buff.Atk.ShouldBe(0.5f, 0.001f);
        Run(logic, 8.2f);
        repo.Buff.IsActive.ShouldBeFalse();
        logic.State.ShouldBeOfType<SkillState.Inactive>();
        logic.Dispose();
    }

    [Test]
    public void DifferentSkillsAddUpAndEndSeparately()
    {
        using var repo = new BattleRepo();
        SkillLogic attack = Create(repo, SkillType.PowerShot);
        SkillLogic critical = Create(repo, SkillType.Critical);
        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.CritUp, ResearchRarity.Rare));
        float researched = repo.Research.Value.CritRate;
        attack.Input(new SkillLogic.Input.Activate());
        critical.Input(new SkillLogic.Input.Activate());
        repo.Buff.Atk.ShouldBe(0.5f, 0.001f);
        repo.Research.Value.CritRate.ShouldBe(researched + 0.4f, 0.001f);
        Run(critical, 8.2f);
        // スキルが切れても、研究で得た分は残る
        repo.Research.Value.CritRate.ShouldBe(researched, 0.001f);
        repo.Buff.Atk.ShouldBe(0.5f, 0.001f);
        attack.Dispose();
        critical.Dispose();
    }

    [Test]
    public void ResearchExtendsEffectsButNotRegeneration()
    {
        using var repo = new BattleRepo();
        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.BuffDurationUp, ResearchRarity.Epic));
        repo.Research.Value.BuffDuration.ShouldBeGreaterThan(1f);
        SkillLogic attack = Create(repo, SkillType.PowerShot);
        SkillLogic regen = Create(repo, SkillType.Regenerate);
        attack.Input(new SkillLogic.Input.Activate());
        regen.Input(new SkillLogic.Input.Activate());
        Run(attack, 9f);
        Run(regen, 10.2f);
        attack.State.ShouldBeOfType<SkillState.Active>();
        regen.State.ShouldBeOfType<SkillState.Inactive>();
        attack.Dispose();
        regen.Dispose();
    }

    /// <summary>
    /// 満タンの間の再生は、余りが追加HPになる。外殻はすぐに追加HPを得る
    /// </summary>
    [Test]
    public void RegenerationOverflowsIntoTheShell()
    {
        using var repo = new BattleRepo();
        float healed = 0f;
        float shell = 0f;
        repo.ShipHealRequested += amount => healed += amount;
        repo.ShipShellRequested += amount => shell += amount;
        repo.NotifyShipHpChanged(500f, 500f);
        SkillLogic regen = Create(repo, SkillType.Regenerate);
        regen.Input(new SkillLogic.Input.Activate());
        Run(regen, 2.05f);
        shell.ShouldBe(24f, 0.01f);

        repo.NotifyShipHpChanged(100f, 500f);
        shell = healed = 0f;
        Run(regen, 1f);
        healed.ShouldBe(12f, 0.01f);
        shell.ShouldBe(0f);

        SkillLogic outer = Create(repo, SkillType.Shell);
        outer.Input(new SkillLogic.Input.Activate());
        shell.ShouldBe(120f, 0.01f);
        regen.Dispose();
        outer.Dispose();
    }

    [Test]
    public void AssistsStartWithTheirDuration()
    {
        using var repo = new BattleRepo();
        var started = new List<(SkillType Type, float Duration)>();
        repo.AssistStarted += (type, duration) => started.Add((type, duration));
        foreach (SkillDefinition skill in SkillCatalog.All.Where(s => s.Assists))
        {
            SkillLogic logic = Create(repo, skill.Type);
            logic.Input(new SkillLogic.Input.Activate());
            started[^1].ShouldBe((skill.Type, skill.Duration));
            logic.Dispose();
        }
    }

    /// <summary>
    /// 総動員は、待ち時間に関係なく2回続けて発動する。発動中のスキルにも、その後に続く
    /// </summary>
    [Test]
    public void MobilizeRunsEverySkillTwice()
    {
        using var repo = new BattleRepo();
        int salvos = 0;
        repo.AssistStarted += (_, _) => salvos++;
        SkillLogic idle = Create(repo, SkillType.Salvo);
        SkillLogic busy = Create(repo, SkillType.PowerShot);
        busy.Input(new SkillLogic.Input.Activate());
        repo.MobilizeSkills(2);
        idle.State.ShouldBeOfType<SkillState.Active>();
        Run(idle, 20f);
        salvos.ShouldBe(2);
        idle.State.ShouldBeOfType<SkillState.Inactive>();
        Run(busy, 23f);
        repo.Buff.Atk.ShouldBe(0.5f, 0.001f);
        Run(busy, 2f);
        repo.Buff.IsActive.ShouldBeFalse();
        idle.Dispose();
        busy.Dispose();
    }
}
