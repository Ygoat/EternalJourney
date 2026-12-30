namespace EternalJourney.Enemy;

using System.Collections.Generic;
using System.Threading.Tasks;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleEffects.State;
using EternalJourney.Common.StatusEffect;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Enemy.Standard;
using Godot;
using Shouldly;

/// <summary>
/// 敵のシーンでの状態異常と相乗効果
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "Cleanup で解放する")]
public class EnemyStatusSceneTest : TestClass
{
    public EnemyStatusSceneTest(Node testScene) : base(testScene) { }

    private BattleRepo _repo = default!;
    private AppRepo _appRepo = default!;
    private BossSceneTestHost _host = default!;
    private BossSceneTestShip _ship = default!;
    private StandardEnemy _enemy = default!;

    private readonly List<SynergyType> _synergies = new();

    [Setup]
    public async Task Setup()
    {
        _repo = new BattleRepo();
        _appRepo = new AppRepo();
        _host = new BossSceneTestHost { BattleRepo = _repo, AppRepo = _appRepo };
        _ship = new BossSceneTestShip();
        _host.EntityTable.Set(0, _ship);
        _enemy = GD.Load<PackedScene>("res://src/enemy/01_NormalEnemy.tscn").Instantiate<StandardEnemy>();
        _host.AddChild(_enemy);
        TestScene.AddChild(_host);
        await Frames(1);
        _enemy.ApplyBuff(new EnemyBuff(100f, 0f, 1));
        _enemy.Spawn(new Vector2(200f, 200f), 0f);
        _synergies.Clear();
        _repo.SynergyTriggered += (type, _) => _synergies.Add(type);
    }

    [Cleanup]
    public void Cleanup()
    {
        _host.Free();
        _ship.Free();
        _repo.Dispose();
        _appRepo.Dispose();
    }

    private T Effect<T>() where T : TimedStatusEffect => _enemy.StatusEffectReceiverManager.Get<T>()!;

    [Test]
    public void PoisonWorksEvenBeforeTheEnemyIsInTheTree()
    {
        // ツリーに入る前の敵に掛けても、時間が進めばダメージを受ける
        var manager = new StatusEffectReceiverManager();
        PoisonEffect poison = manager.Get<PoisonEffect>()!;
        int ticks = 0;
        poison.Ticked += () => ticks++;
        poison.Apply();
        poison.IsActive.ShouldBeTrue();
        for (int i = 0; i < 25; i++)
        {
            poison._Process(0.1);
        }
        ticks.ShouldBe(2);
        manager.RemoveAll();
        poison.IsActive.ShouldBeFalse();
        poison.Free();
        manager.Free();
    }

    [Test]
    public void PoisonTicksReduceDurability()
    {
        float before = _enemy.Status.CurrentDur;
        Effect<PoisonEffect>().Apply();
        _enemy.IsPoisoned.ShouldBeTrue();
        Effect<PoisonEffect>()._Process(PoisonEffect.DAMAGE_INTERVAL);
        (before - _enemy.Status.CurrentDur).ShouldBe(_repo.PoisonDamage, 0.001f);
    }

    [Test]
    public void ExplosionOnStunnedEnemyShatters()
    {
        float before = _enemy.Status.CurrentDur;
        _enemy.TakeDamage(3f, DamageKind.Explosion);
        (before - _enemy.Status.CurrentDur).ShouldBe(3f, 0.001f);
        _synergies.ShouldBeEmpty();

        Effect<StunEffect>().Apply();
        before = _enemy.Status.CurrentDur;
        _enemy.TakeDamage(3f, DamageKind.Explosion);
        (before - _enemy.Status.CurrentDur).ShouldBe(9f, 0.001f);
        _synergies.ShouldBe(new[] { SynergyType.Shatter });
    }

    /// <summary>
    /// 相乗効果で倒した敵だけが破裂する（1回だけ、自分には当てない）
    /// </summary>
    [Test]
    public async Task EnemyKilledBySynergyBursts()
    {
        var blasts = new List<BlastRequest>();
        _repo.BlastRequested += blasts.Add;
        Effect<PoisonEffect>().Apply();

        _enemy.TakeDamage(1e6f, DamageKind.Laser, WeaponType.Laser);
        // 倒れたことは次の物理フレームで伝わる。それまでに毒などが当たっても印は消えない
        _enemy.TakeDamage(1f, DamageKind.Poison);
        await Frames(4);

        blasts.Count.ShouldBe(1);
        blasts[0].Kind.ShouldBe(DamageKind.Burst);
        blasts[0].Weapon.ShouldBe(WeaponType.Laser);
        blasts[0].Source.ShouldBe(_enemy);
        blasts[0].Damage.ShouldBe(_enemy.Status.MaxDur * WeaponSynergy.BURST_DAMAGE_RATE, 0.001f);
    }

    [Test]
    public async Task EnemyKilledWithoutSynergyDoesNotBurst()
    {
        var blasts = new List<BlastRequest>();
        _repo.BlastRequested += blasts.Add;

        _enemy.TakeDamage(1e6f, DamageKind.Laser, WeaponType.Laser);
        // 倒れたことは次の物理フレームで伝わる。それまでに毒などが当たっても印は消えない
        _enemy.TakeDamage(1f, DamageKind.Poison);
        await Frames(4);

        _enemy.IsInsideTree().ShouldBeFalse();
        blasts.ShouldBeEmpty();
    }

    [Test]
    public async Task EnemyDiesWhileStunnedAndComesBackClean()
    {
        int destroyed = 0;
        _repo.EnemyDestroyed += _ => destroyed++;
        Effect<StunEffect>().Apply();
        Effect<PoisonEffect>().Apply();
        _enemy.Modulate.ShouldNotBe(Colors.White);

        _enemy.TakeDamage(1e6f, DamageKind.Laser);
        destroyed.ShouldBe(1);
        _synergies.ShouldBe(new[] { SynergyType.Overheat, SynergyType.Ignite });
        // 同じ敵が2回倒されることはない
        _enemy.TakeDamage(1f, DamageKind.Laser);
        destroyed.ShouldBe(1);

        await Frames(2);
        _enemy.IsInsideTree().ShouldBeFalse();
        _enemy.IsStunned.ShouldBeFalse();
        _enemy.IsPoisoned.ShouldBeFalse();
        _enemy.Modulate.ShouldBe(Colors.White);
        _host.AddChild(_enemy);
    }

    [Test]
    public void SynergyTextIsThrottledPerType()
    {
        var logic = new BattleEffectsLogic();
        logic.Set<IBattleRepo>(_repo);
        logic.Set<IAppRepo>(_appRepo);
        var texts = new List<string>();
        using (var binding = logic.Bind())
        {
            binding.OnOutput((in BattleEffectsLogic.Output.ShowSynergy o) => texts.Add(o.Text));
            logic.Start<BattleEffectsState.Active>();
            Effect<StunEffect>().Apply();
            Effect<PoisonEffect>().Apply();
            _enemy.TakeDamage(1f, DamageKind.Explosion);
            _enemy.TakeDamage(1f, DamageKind.Explosion);
            _enemy.TakeDamage(1f, DamageKind.Laser);
            string.Join("・", texts).ShouldBe("粉砕・過熱");
            logic.Input(new BattleEffectsLogic.Input.Tick(BattleEffectsLogic.SYNERGY_INTERVAL + 0.01));
            _enemy.TakeDamage(1f, DamageKind.Explosion);
            texts.Count.ShouldBe(3);
        }
        logic.Dispose();
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
