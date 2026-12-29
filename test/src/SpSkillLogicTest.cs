namespace EternalJourney.SpSkillEffectArea.State;

using System;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Enemy.Standard;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class SpSkillLogicTest : TestClass
{
    public SpSkillLogicTest(Node testScene) : base(testScene) { }

    private static int _bursts;
    private static SpSkillLogic.Output.Burst _lastBurst;

    private static SpSkillLogic Create(BattleRepo battleRepo, SpSkillType type)
    {
        var gameRepo = new GameRepo();
        gameRepo.SetSelectedSpSkill(type);
        var logic = new SpSkillLogic();
        logic.Set<IBattleRepo>(battleRepo);
        logic.Set<IGameRepo>(gameRepo);
        _bursts = 0;
        var binding = logic.Bind();
        binding.OnOutput((in SpSkillLogic.Output.Burst o) => { _bursts++; _lastBurst = o; });
        logic.Start<SpSkillState.Ready>();
        return logic;
    }

    private static void FillAndActivate(BattleRepo repo)
    {
        int kills = (int)Math.Ceiling(100f / BattleRepo.BASE_SP_GAIN) + 1;
        var enemy = new StandardEnemy();
        for (int i = 0; i < kills; i++)
        {
            repo.OnEnemyDestroyed(enemy);
        }
        enemy.Free();
        repo.ActivateSP();
    }

    [Test]
    public void BigDamageBurstsWithoutDebuff()
    {
        using var repo = new BattleRepo();
        var logic = Create(repo, SpSkillType.BigDamage);

        FillAndActivate(repo);

        _bursts.ShouldBe(1);
        _lastBurst.Damage.ShouldBe(300f, 0.001f);
        _lastBurst.Stun.ShouldBeFalse();
        repo.EnemyAtkMultiplier.ShouldBe(1f);
        logic.State.ShouldBeOfType<SpSkillState.Ready>();
        logic.Dispose();
    }

    [Test]
    public void AttackDownDebuffExpiresAfterDuration()
    {
        using var repo = new BattleRepo();
        var logic = Create(repo, SpSkillType.AttackDown);

        FillAndActivate(repo);

        repo.EnemyAtkMultiplier.ShouldBe(0.5f);
        logic.Input(new SpSkillLogic.Input.Process(9.5));
        repo.EnemyAtkMultiplier.ShouldBe(0.5f);
        logic.Input(new SpSkillLogic.Input.Process(0.6));
        repo.EnemyAtkMultiplier.ShouldBe(1f);
        logic.State.ShouldBeOfType<SpSkillState.Ready>();
        logic.Dispose();
    }

    [Test]
    public void ReactivationDuringDebuffRestartsDuration()
    {
        using var repo = new BattleRepo();
        var logic = Create(repo, SpSkillType.FireRateDown);

        FillAndActivate(repo);
        logic.Input(new SpSkillLogic.Input.Process(8.0));
        FillAndActivate(repo);
        logic.Input(new SpSkillLogic.Input.Process(8.0));

        _bursts.ShouldBe(2);
        repo.EnemyFireIntervalMultiplier.ShouldBe(2f);
        logic.Dispose();
    }

    [Test]
    public void BarrierProtectsShipForItsDurationWithoutBurst()
    {
        using var repo = new BattleRepo();
        var logic = Create(repo, SpSkillType.Barrier);
        SpSkillDefinition def = SpSkillCatalog.Get(SpSkillType.Barrier);

        FillAndActivate(repo);

        _bursts.ShouldBe(0);
        repo.ShipBarrier.Value.ShouldBeTrue();
        logic.Input(new SpSkillLogic.Input.Process(def.BarrierDuration - 0.1));
        repo.ShipBarrier.Value.ShouldBeTrue();
        logic.Input(new SpSkillLogic.Input.Process(0.2));
        repo.ShipBarrier.Value.ShouldBeFalse();
        logic.State.ShouldBeOfType<SpSkillState.Ready>();
        logic.Dispose();
    }

    [Test]
    public void HackAndSparkBurstCarryTheirStatus()
    {
        using var repo = new BattleRepo();
        var logic = Create(repo, SpSkillType.Hack);
        FillAndActivate(repo);
        _lastBurst.Hack.ShouldBeTrue();
        _lastBurst.Spark.ShouldBeFalse();
        _lastBurst.StatusDuration.ShouldBe(SpSkillCatalog.Get(SpSkillType.Hack).StatusDuration);
        logic.Dispose();

        using var repo2 = new BattleRepo();
        var logic2 = Create(repo2, SpSkillType.Spark);
        FillAndActivate(repo2);
        _lastBurst.Spark.ShouldBeTrue();
        _lastBurst.Damage.ShouldBeGreaterThan(0f);
        logic2.Dispose();
    }
}
