namespace EternalJourney.SpSkillEffectArea.State;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class SpSkillLogicTest : TestClass
{
    public SpSkillLogicTest(Node testScene) : base(testScene) { }

    private static int _bursts;

    private static SpSkillLogic Create(BattleRepo battleRepo, SpSkillType type)
    {
        var gameRepo = new GameRepo();
        gameRepo.SetSelectedSpSkill(type);
        var logic = new SpSkillLogic();
        logic.Set<IBattleRepo>(battleRepo);
        logic.Set<IGameRepo>(gameRepo);
        _bursts = 0;
        var binding = logic.Bind();
        binding.OnOutput((in SpSkillLogic.Output.Burst _) => _bursts++);
        // 狙いは決まった場所に付ける（どこを狙うかは View の役目）
        binding.OnOutput((in SpSkillLogic.Output.AimBlast _) => logic.Input(new SpSkillLogic.Input.BlastAimed(new Vector2(10f, 20f))));
        logic.Start<SpSkillState.Ready>();
        return logic;
    }

    private static void FillAndActivate(BattleRepo repo)
    {
        repo.AddEnergy(100f);
        repo.ActivateSP();
    }

    [Test]
    public void ThirtySkillsInThreeEqualGroups()
    {
        SpSkillCatalog.All.Count.ShouldBe(30);
        SpSkillCatalog.All.Select(d => d.Name).Distinct().Count().ShouldBe(30);
        SpSkillCatalog.All.GroupBy(d => d.Group).ShouldAllBe(g => g.Count() == 10);
        foreach (SpSkillType type in System.Enum.GetValues<SpSkillType>())
        {
            SpSkillDefinition def = SpSkillCatalog.Get(type);
            // 何も起きないSPスキルはない
            (def.Burst != null || def.Barrage != null || def.Buff.IsActive || def.Heal > 0f).ShouldBeTrue(def.Name);
            (def.Buff.IsActive == def.BuffDuration > 0f).ShouldBeTrue(def.Name);
        }
    }

    [Test]
    public void BigDamageBurstsWithoutLastingEffect()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.BigDamage);
        FillAndActivate(repo);

        _bursts.ShouldBe(1);
        repo.Buff.IsActive.ShouldBeFalse();
        logic.State.ShouldBeOfType<SpSkillState.Ready>();
        logic.Dispose();
    }

    [Test]
    public void DebuffExpiresAfterDuration()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.AttackDown);
        FillAndActivate(repo);

        repo.Buff.EnemyAtkMultiplier.ShouldBe(0.5f);
        logic.Input(new SpSkillLogic.Input.Process(9.5));
        repo.Buff.EnemyAtkMultiplier.ShouldBe(0.5f);
        logic.Input(new SpSkillLogic.Input.Process(0.6));
        repo.Buff.EnemyAtkMultiplier.ShouldBe(1f);
        logic.State.ShouldBeOfType<SpSkillState.Ready>();
        logic.Dispose();
    }

    [Test]
    public void ReactivationRestartsDuration()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.FireRateDown);

        FillAndActivate(repo);
        logic.Input(new SpSkillLogic.Input.Process(8.0));
        FillAndActivate(repo);
        logic.Input(new SpSkillLogic.Input.Process(8.0));

        _bursts.ShouldBe(2);
        repo.Buff.EnemyFireIntervalMultiplier.ShouldBe(2f);
        logic.Dispose();
    }

    [Test]
    public void BarrierProtectsShipForItsDurationWithoutBurst()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.Barrier);
        float duration = SpSkillCatalog.Get(SpSkillType.Barrier).BuffDuration;
        FillAndActivate(repo);

        _bursts.ShouldBe(0);
        repo.ShipBarrier.Value.ShouldBeTrue();
        logic.Input(new SpSkillLogic.Input.Process(duration - 0.1));
        repo.ShipBarrier.Value.ShouldBeTrue();
        logic.Input(new SpSkillLogic.Input.Process(0.2));
        repo.ShipBarrier.Value.ShouldBeFalse();
        logic.Dispose();
    }

    [Test]
    public void TripleWaveReleasesThreeWavesInOrder()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.TripleWave);
        FillAndActivate(repo);
        _bursts.ShouldBe(1);
        logic.Input(new SpSkillLogic.Input.Process(SpSkillLogic.WAVE_INTERVAL + 0.01));
        _bursts.ShouldBe(2);
        logic.State.ShouldBeOfType<SpSkillState.Effecting>();
        logic.Input(new SpSkillLogic.Input.Process(SpSkillLogic.WAVE_INTERVAL));
        _bursts.ShouldBe(3);
        logic.State.ShouldBeOfType<SpSkillState.Ready>();
        logic.Dispose();
    }

    [Test]
    public void BarrageDropsEveryBlast()
    {
        using var repo = new BattleRepo();
        var blasts = new List<BlastRequest>();
        repo.BlastRequested += blasts.Add;
        SpSkillLogic logic = Create(repo, SpSkillType.MeteorRain);
        SpBarrage barrage = SpSkillCatalog.Get(SpSkillType.MeteorRain).Barrage!;
        FillAndActivate(repo);
        for (int i = 0; i < 60 * 6; i++)
        {
            logic.Input(new SpSkillLogic.Input.Process(1.0 / 60.0));
        }
        blasts.Count.ShouldBe(barrage.Count);
        blasts[0].ShouldBe(new BlastRequest(new Vector2(10f, 20f), barrage.Radius, barrage.Damage, Heavy: true));
        logic.State.ShouldBeOfType<SpSkillState.Ready>();
        logic.Dispose();
    }

    [Test]
    public void EvolveDriveLendsEveryEvolutionAndTakesThemBack()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.EvolveDrive);
        FillAndActivate(repo);
        foreach (EvolutionDefinition evolution in EvolutionCatalog.All)
        {
            repo.Research.Value.Has(evolution.Effect).ShouldBeTrue(evolution.Type.ToString());
        }
        logic.Input(new SpSkillLogic.Input.Process(10.1));
        repo.Research.Value.Evolutions.ShouldBe(Evolution.None);
        logic.Dispose();
    }

    [Test]
    public void SkillRefreshReachesTheRepo()
    {
        using var repo = new BattleRepo();
        int refreshed = 0;
        repo.SkillRefreshRequested += () => refreshed++;
        SpSkillLogic logic = Create(repo, SpSkillType.SkillRefresh);
        FillAndActivate(repo);
        refreshed.ShouldBe(1);
        logic.Dispose();
    }

    /// <summary>
    /// 与える効果に合った色で、波の数だけ輪が出る（衝撃波のない SP でも発動の合図として1つ出す）
    /// </summary>
    [Test]
    public void EveryWaveIsShownInTheToneOfItsEffect()
    {
        SpSkillCatalog.Get(SpSkillType.PlagueWave).Tone.ShouldBe(EffectTone.Poison);
        SpSkillCatalog.Get(SpSkillType.AbsoluteZero).Tone.ShouldBe(EffectTone.Freeze);
        SpSkillCatalog.Get(SpSkillType.VampireWave).Tone.ShouldBe(EffectTone.Repair);
        SpSkillCatalog.Get(SpSkillType.MeteorRain).Tone.ShouldBe(EffectTone.Blast);

        foreach ((SpSkillType type, int waves) in new[] { (SpSkillType.TripleWave, 3), (SpSkillType.Overclock, 1) })
        {
            using var repo = new BattleRepo();
            var tones = new List<EffectTone>();
            SpSkillLogic logic = Create(repo, type);
            logic.Bind().OnOutput((in SpSkillLogic.Output.ShowWave output) => tones.Add(output.Tone));
            FillAndActivate(repo);
            for (int i = 0; i < 40; i++)
            {
                logic.Input(new SpSkillLogic.Input.Process(0.1));
            }
            tones.Count.ShouldBe(waves);
            logic.Dispose();
        }
    }

    [Test]
    public void FullRepairKeepsHealingForAWhile()
    {
        using var repo = new BattleRepo();
        float healed = 0f;
        repo.ShipHealRequested += amount => healed += amount;
        SpSkillLogic logic = Create(repo, SpSkillType.FullRepair);
        FillAndActivate(repo);
        healed.ShouldBe(600f);
        for (int i = 0; i < 90; i++)
        {
            logic.Input(new SpSkillLogic.Input.Process(0.1));
        }
        // 8秒間の毎秒の回復も加わる
        healed.ShouldBe(600f + (30f * 8f));
        logic.Dispose();
    }

    [Test]
    public void EnemyTouchedByWaveGetsItsStatus()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.VirusStorm);
        FillAndActivate(repo);
        var enemy = new TouchedEnemy();
        StatusHolder status = repo.Status.Register(enemy, EnemyKind.Normal);
        logic.Input(new SpSkillLogic.Input.EnemyTouched(enemy));
        status.IsConfused.ShouldBeTrue();
        // 腐食は、いきなり Lv2 から始まる
        status.LevelOf(StatusElement.Corrosion).ShouldBe(2);
        enemy.Damage.ShouldBe(20f);
        enemy.Free();
        logic.Dispose();
    }

    [Test]
    public void StoppedEnemyNeitherMovesNorShoots()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.AbsoluteZero);
        FillAndActivate(repo);
        var enemy = new TouchedEnemy();
        StatusHolder status = repo.Status.Register(enemy, EnemyKind.Normal);
        logic.Input(new SpSkillLogic.Input.EnemyTouched(enemy));
        status.MoveSpeedScale.ShouldBe(0f);
        status.CanShoot.ShouldBeFalse();
        // ボスは射撃だけが止まる
        StatusHolder boss = repo.Status.Register(enemy, species: null);
        logic.Input(new SpSkillLogic.Input.EnemyTouched(enemy));
        boss.MoveSpeedScale.ShouldBe(1f);
        boss.CanShoot.ShouldBeFalse();
        enemy.Free();
        logic.Dispose();
    }
}

/// <summary>
/// 受けたダメージだけを覚える敵
/// </summary>
public partial class TouchedEnemy : BaseEnemy, IBaseEnemy
{
    public float Damage { get; private set; }

    bool IStatusTarget.IsDefeated => false;

    void IBaseEnemy.TakeDamage(float damage, DamageKind kind, WeaponSource? source) => Damage += damage;
}
