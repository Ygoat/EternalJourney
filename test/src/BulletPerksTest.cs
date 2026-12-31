namespace EternalJourney.Bullet.Standard.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Bullet.Base;
using EternalJourney.Bullet.Strategies.Collision;
using EternalJourney.Bullet.Strategies.Movement;
using EternalJourney.Common.Traits;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Enemy.Base;
using Godot;
using Shouldly;

/// <summary>
/// 増えた弾の特別な働き
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "Cleanup で解放する")]
public class BulletPerksTest : TestClass
{
    public BulletPerksTest(Node testScene) : base(testScene) { }

    private BattleRepo _repo = default!;
    private BaseEnemy _enemy = default!;
    private BaseBullet _bullet = default!;
    private BulletLogic _logic = default!;
    private readonly List<BlastRequest> _blasts = new();
    private readonly List<BulletLogic.Output.Chain> _chains = new();
    private readonly List<BulletLogic.Output.Clone> _clones = new();
    private readonly List<BulletLogic.Output.Grown> _grown = new();
    private int _ricochets;

    private void Fly(BulletPerks perks, float durability = 10f, IBulletCollisionStrategy? collision = null)
    {
        _bullet = new BaseBullet
        {
            Status = new Status { MaxDur = durability, CurrentDur = durability, Atk = 2f },
            PerkConfig = perks,
            IsPlayerOwned = true,
        };
        if (collision != null)
        {
            _bullet.CollisionStrategy = collision;
        }
        _logic = new BulletLogic();
        _logic.Set<IBattleRepo>(_repo);
        _logic.Set<IBaseBullet>(_bullet);
        var binding = _logic.Bind();
        binding.OnOutput((in BulletLogic.Output.Chain o) => _chains.Add(o));
        binding.OnOutput((in BulletLogic.Output.Clone o) => _clones.Add(o));
        binding.OnOutput((in BulletLogic.Output.Grown o) => _grown.Add(o));
        binding.OnOutput((in BulletLogic.Output.Ricochet _) => _ricochets++);
        binding.OnOutput((in BulletLogic.Output.CurrentDurChange o) => _bullet.Status.CurrentDur = o.CurrentDur);
        _logic.Start<BulletState.EmitWait>();
        _logic.Input(new BulletLogic.Input.Emit(Vector2.Zero, 0f));
    }

    private void Step(float elapsed) => _logic.Input(new BulletLogic.Input.PhysicsProcess(
        new BulletMotion(Vector2.One, Vector2.Right, 1f, elapsed, 1f / 60f, Vector2.Zero, null),
        new LinearBulletMovement(),
        new Rect2(0f, 0f, 720f, 1280f)));

    [Setup]
    public void Setup()
    {
        _repo = new BattleRepo { Roll = () => 0.5 };
        _repo.BlastRequested += _blasts.Add;
        _enemy = new BaseEnemy();
        _blasts.Clear();
        _chains.Clear();
        _clones.Clear();
        _grown.Clear();
        _ricochets = 0;
    }

    [Cleanup]
    public void Cleanup()
    {
        _logic.Dispose();
        _enemy.Free();
        _bullet.Free();
        _repo.Dispose();
    }

    [Test]
    public void HitHealsChainsAndRicochets()
    {
        float healed = 0f;
        _repo.ShipHealRequested += amount => healed += amount;
        Fly(new BulletPerks { LeechHeal = 0.6f, ChainCount = 3, ChainDamageRate = 0.5f, RicochetRange = 200f }, durability: 2f);
        _logic.Input(new BulletLogic.Input.EnemyHit(_enemy));
        healed.ShouldBe(0.6f, 0.001f);
        _chains.Count.ShouldBe(1);
        _chains[0].Count.ShouldBe(3);
        _ricochets.ShouldBe(1);
        // 尽きた弾は跳ねない
        _logic.Input(new BulletLogic.Input.EnemyHit(_enemy));
        _ricochets.ShouldBe(1);
        _logic.State.ShouldBeOfType<BulletState.EmitWait>();
    }

    [Test]
    public void ChainLightningEvolutionDependsOnTheRoll()
    {
        _repo.ApplyResearchCard(new ResearchCard(ResearchCardType.ChainLightning, ResearchRarity.Evolution));
        Fly(new BulletPerks());
        _logic.Input(new BulletLogic.Input.EnemyHit(_enemy));
        _chains.ShouldBeEmpty();
        _repo.Roll = () => EvolutionCatalog.StepOf(Evolution.ChainLightning, 1).Chance - 0.01;
        _logic.Input(new BulletLogic.Input.EnemyHit(_enemy));
        _chains[0].Count.ShouldBe(EvolutionCatalog.StepOf(Evolution.ChainLightning, 1).Amount);
    }

    /// <summary>
    /// 分身弾: 当たるたびに1発生まれ、分身からは生まれない
    /// </summary>
    [Test]
    public void HitMakesOneCloneButClonesDoNot()
    {
        _repo.ApplyResearchCard(new ResearchCard(ResearchCardType.CloneShot, ResearchRarity.Rare));
        Fly(new BulletPerks());
        _logic.Input(new BulletLogic.Input.EnemyHit(_enemy));
        _logic.Input(new BulletLogic.Input.EnemyHit(_enemy));
        _clones.Count.ShouldBe(2);
        _clones[0].Rate.ShouldBe(_repo.Research.Value.ShotCloneRate);
        Mathf.Abs(_clones[0].Angle).ShouldBeGreaterThan(Mathf.DegToRad(40f));

        _bullet.IsClone = true;
        _logic.Input(new BulletLogic.Input.EnemyHit(_enemy));
        _clones.Count.ShouldBe(2);
    }

    /// <summary>
    /// 成長弾: 飛んだ道のりに応じて強く大きくなり、決まった所で止まる
    /// </summary>
    [Test]
    public void ShotsGrowWithDistanceUpToTheLimit()
    {
        _repo.ApplyResearchCard(new ResearchCard(ResearchCardType.GrowingShot, ResearchRarity.Epic));
        float rate = _repo.Research.Value.ShotGrowthRate;
        Fly(new BulletPerks());
        void Travel() => _logic.Input(new BulletLogic.Input.PhysicsProcess(
            new BulletMotion(Vector2.One, Vector2.Right, 60f, 0.1f, 0.1f, Vector2.Zero, null), new LinearBulletMovement(), new Rect2(0f, 0f, 720f, 1280f)));
        Travel();
        _grown[0].Damage.ShouldBeGreaterThan(1f);
        _grown[0].Damage.ShouldBeLessThan(1f + rate);
        for (int i = 0; i < 20; i++)
        {
            Travel();
        }
        _grown[^1].Damage.ShouldBe(1f + rate, 0.001f);
        _grown[^1].Size.ShouldBeGreaterThan(1f);
        _grown.Count.ShouldBeLessThan(10);
    }

    [Test]
    public void PlasmaPulsesWhileFlying()
    {
        Fly(new BulletPerks { PulseInterval = 0.5f, PulseRadius = 70f });
        Step(0.4f);
        _blasts.ShouldBeEmpty();
        Step(0.51f);
        Step(0.6f);
        _blasts.Count.ShouldBe(1);
        Step(1.01f);
        _blasts.Count.ShouldBe(2);
        _blasts[0].Radius.ShouldBe(70f);
    }

    [Test]
    public void MineExplodesWhenItsTimeIsUpAndClusterSpreads()
    {
        Fly(new BulletPerks { LifeSeconds = 7f, ClusterCount = 6, ClusterRadius = 48f }, 1f, new ExplosionCollisionStrategy());
        TestScene.AddChild(_bullet);
        Step(6.9f);
        _logic.State.ShouldBeOfType<BulletState.InFlight>();
        Step(7.1f);
        _logic.State.ShouldBeOfType<BulletState.Blast>();
        _blasts.Count.ShouldBe(6);
        TestScene.RemoveChild(_bullet);
    }
}
