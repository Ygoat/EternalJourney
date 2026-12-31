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
        logic.Start<SpSkillState.Ready>();
        return logic;
    }

    private static void FillAndActivate(BattleRepo repo)
    {
        repo.AddEnergy(100f);
        repo.ActivateSP();
    }

    [Test]
    public void EverySpDoesSomething()
    {
        SpSkillCatalog.All.Count.ShouldBe(11);
        SpSkillCatalog.All.Select(d => d.Name).Distinct().Count().ShouldBe(11);
        foreach (SpSkillType type in System.Enum.GetValues<SpSkillType>())
        {
            SpSkillDefinition def = SpSkillCatalog.Get(type);
            (def.Burst != null || def.Buff.IsActive || def.MobilizeRuns > 0).ShouldBeTrue(def.Name);
            (def.Buff.IsActive == def.BuffDuration > 0f).ShouldBeTrue(def.Name);
        }
        // 6つの属性を Lv3 にするものが、1つずつある
        SpSkillCatalog.All.Select(d => d.Burst?.Forces).Where(e => e != null).Distinct().Count().ShouldBe(StatusElements.COUNT);
    }

    [Test]
    public void AnnihilateBurstsWithoutLastingEffect()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.Annihilate);
        FillAndActivate(repo);
        _bursts.ShouldBe(1);
        repo.Buff.IsActive.ShouldBeFalse();
        logic.State.ShouldBeOfType<SpSkillState.Ready>();

        var enemy = new TouchedEnemy();
        logic.Input(new SpSkillLogic.Input.EnemyTouched(enemy));
        enemy.Damage.ShouldBe(250f);
        enemy.Free();
        logic.Dispose();
    }

    [Test]
    public void FortressCoversTheShipAndExpires()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.Fortress);
        FillAndActivate(repo);
        _bursts.ShouldBe(0);
        repo.ShipShield.Value.ShouldBe(ShieldForm.Dome);
        repo.Buff.DamageTakenMultiplier.ShouldBe(0.4f, 0.001f);
        repo.Buff.TurretAtk.ShouldBe(0.5f);
        logic.Input(new SpSkillLogic.Input.Process(9.9));
        repo.ShipShield.Value.ShouldBe(ShieldForm.Dome);
        logic.Input(new SpSkillLogic.Input.Process(0.2));
        repo.ShipShield.Value.ShouldBe(ShieldForm.None);
        logic.State.ShouldBeOfType<SpSkillState.Ready>();
        logic.Dispose();
    }

    [Test]
    public void ReactivationRestartsDuration()
    {
        using var repo = new BattleRepo();
        SpSkillLogic logic = Create(repo, SpSkillType.FullBurst);
        FillAndActivate(repo);
        logic.Input(new SpSkillLogic.Input.Process(6.0));
        FillAndActivate(repo);
        logic.Input(new SpSkillLogic.Input.Process(6.0));
        repo.Buff.FireRate.ShouldBe(1f);
        repo.Buff.Range.ShouldBe(0.5f);
        logic.Input(new SpSkillLogic.Input.Process(2.1));
        repo.Buff.IsActive.ShouldBeFalse();
        logic.Dispose();
    }

    [Test]
    public void MobilizeReachesTheRepo()
    {
        using var repo = new BattleRepo();
        int runs = 0;
        repo.SkillsMobilized += count => runs += count;
        SpSkillLogic logic = Create(repo, SpSkillType.Mobilize);
        FillAndActivate(repo);
        runs.ShouldBe(2);
        logic.Dispose();
    }

    /// <summary>
    /// 与える効果に合った色で、輪が1つ出る（衝撃波のない SP でも、発動の合図として出す）
    /// </summary>
    [Test]
    public void EverySpShowsOneWaveInItsTone()
    {
        foreach (SpSkillDefinition def in SpSkillCatalog.All)
        {
            using var repo = new BattleRepo();
            var tones = new List<EffectTone>();
            SpSkillLogic logic = Create(repo, def.Type);
            logic.Bind().OnOutput((in SpSkillLogic.Output.ShowWave output) => tones.Add(output.Tone));
            FillAndActivate(repo);
            tones.ShouldBe(new[] { def.Tone });
            logic.Dispose();
        }
    }

    [Test]
    public void EnemyTouchedByWaveIsForcedToLv3()
    {
        foreach (SpSkillDefinition def in SpSkillCatalog.All.Where(d => d.Burst?.Forces != null))
        {
            using var repo = new BattleRepo();
            SpSkillLogic logic = Create(repo, def.Type);
            FillAndActivate(repo);
            var enemy = new TouchedEnemy();
            StatusHolder status = repo.Status.Register(enemy, EnemyKind.Normal);
            logic.Input(new SpSkillLogic.Input.EnemyTouched(enemy));
            // 掌握は、溜まる代わりに混乱が始まる
            (def.Burst!.Forces == StatusElement.Control ? status.IsConfused : status.LevelOf(def.Burst.Forces!.Value) == 3).ShouldBeTrue(def.Name);
            enemy.Free();
            logic.Dispose();
        }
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
