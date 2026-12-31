namespace EternalJourney.Enemy;

using System.Collections.Generic;
using System.Threading.Tasks;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Enemy.Guardian;
using EternalJourney.Enemy.Guardian.State;
using EternalJourney.Enemy.Lancer;
using EternalJourney.Enemy.Lancer.State;
using EternalJourney.Enemy.Leech;
using EternalJourney.Enemy.Leech.State;
using EternalJourney.Enemy.Standard;
using Godot;
using Shouldly;

/// <summary>
/// 盾持ち機・光線砲機・吸着機のシーン
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "Cleanup で解放する")]
public class NewEnemySceneTest : TestClass
{
    public NewEnemySceneTest(Node testScene) : base(testScene) { }

    private static readonly Vector2 ShipCenter = new(360f, 640f);

    private BattleRepo _repo = default!;
    private AppRepo _appRepo = default!;
    private BossSceneTestHost _host = default!;
    private BossSceneTestShip _ship = default!;
    private Node2D _markers = default!;
    private float _damage;
    private readonly List<Vector2> _strikes = new();

    [Setup]
    public void Setup()
    {
        _repo = new BattleRepo();
        _appRepo = new AppRepo();
        _host = new BossSceneTestHost { BattleRepo = _repo, AppRepo = _appRepo };
        _markers = new Node2D { Position = ShipCenter };
        _markers.AddChild(new Marker2D());
        _host.AddChild(_markers);
        _ship = new BossSceneTestShip { Position = ShipCenter, TargetMarkers = _markers };
        _host.EntityTable.Set(0, _ship);
        TestScene.AddChild(_host);
        _damage = 0f;
        _strikes.Clear();
        _repo.ShipDamageRequested += atk => _damage += atk;
        _repo.ShieldStruck += _strikes.Add;
    }

    [Cleanup]
    public void Cleanup()
    {
        _host.Free();
        _ship.Free();
        _repo.Dispose();
        _appRepo.Dispose();
    }

    private async Task<T> Spawn<T>(string scene, Vector2 position) where T : StandardEnemy
    {
        T enemy = GD.Load<PackedScene>($"res://src/enemy/{scene}.tscn").Instantiate<T>();
        _host.AddChild(enemy);
        await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        enemy.ApplyBuff(EnemyBuff.None);
        enemy.Spawn(position, 0f);
        return enemy;
    }

    private static void Run(StandardEnemy enemy, float seconds)
    {
        const float STEP = 1f / 60f;
        for (float t = 0f; t < seconds; t += STEP)
        {
            enemy.OnPhysicsProcess(STEP);
        }
    }

    /// <summary>
    /// 蛇行機は左右に揺れながら、通常機とほぼ同じ速さで船に近づく
    /// </summary>
    [Test]
    public async Task WeaverClosesInAlmostAsFastAsTheNormalEnemy()
    {
        var start = new Vector2(360f, 0f);
        var progress = new List<float>();
        foreach (string scene in new List<string> { "01_NormalEnemy", "02_SineWaveEnemy" })
        {
            StandardEnemy enemy = await Spawn<StandardEnemy>(scene, start);
            // 移動戦略はプールから出るときに作られる
            enemy.OnAcquired();
            enemy.Spawn(start, 0f);
            float widest = 0f;
            for (int i = 0; i < 240; i++)
            {
                enemy.OnPhysicsProcess(1f / 60f);
                widest = Mathf.Max(widest, Mathf.Abs(enemy.GlobalPosition.X - start.X));
            }
            progress.Add(enemy.GlobalPosition.Y - start.Y);
            (widest > 40f).ShouldBe(scene == "02_SineWaveEnemy", scene);
            enemy.RemoveSelf();
        }
        progress[1].ShouldBeInRange(progress[0] * 0.8f, progress[0]);
    }

    [Test]
    public async Task GuardianDrawsFireUntilItsShieldBreaks()
    {
        GuardianEnemy guardian = await Spawn<GuardianEnemy>("14_GuardianEnemy", new Vector2(360f, 100f));
        guardian.DrawsFire.ShouldBeTrue();
        guardian.DamageTakenScale.ShouldBe(GuardianEnemyLogic.GUARD_DAMAGE);

        guardian.Status.CurrentDur = guardian.Status.MaxDur * 0.4f;
        Run(guardian, 0.05f);
        guardian.Logic.State.ShouldBeOfType<GuardianEnemyState.Broken>();
        guardian.DrawsFire.ShouldBeFalse();
        guardian.DamageTakenScale.ShouldBe(1f);

        // プールから出直すと、また盾を構える
        guardian.RemoveSelf();
        guardian.ApplyBuff(EnemyBuff.None);
        guardian.Spawn(new Vector2(360f, 100f), 0f);
        guardian.DrawsFire.ShouldBeTrue();
    }

    [Test]
    public async Task LancerChargesBeforeBurningTheShield()
    {
        LancerEnemy lancer = await Spawn<LancerEnemy>("18_LancerEnemy", new Vector2(360f, 250f));
        Run(lancer, lancer.ChargeDuration * 0.8f);
        lancer.Logic.State.ShouldBeOfType<LancerEnemyState.Charging>();
        _damage.ShouldBe(0f);

        Run(lancer, (lancer.ChargeDuration * 0.2f) + lancer.BeamDuration + 0.2f);
        lancer.Logic.State.ShouldBeOfType<LancerEnemyState.Cooling>();
        _damage.ShouldBe(lancer.BeamAtk * lancer.BeamDuration, lancer.BeamAtk * 0.05f);
        // 光線は船の内側ではなく、シールドの面に当たる
        _strikes.ShouldNotBeEmpty();
        _strikes.ShouldAllBe(at => Mathf.Abs(_ship.Hull.Distance(at)) < 1f);
    }

    [Test]
    public async Task LeechHoldsOnToTheHullAndDrainsHpAndSp()
    {
        _repo.AddEnergy(50f);
        LeechEnemy leech = await Spawn<LeechEnemy>("19_LeechEnemy", new Vector2(360f, 380f));
        _damage.ShouldBe(0f);
        Run(leech, 3f);
        leech.Logic.State.ShouldBeOfType<LeechEnemyState.Latched>();
        _damage.ShouldBeGreaterThan(0f);
        _repo.SpPercent.ShouldBeLessThan(50f);
        _ship.Hull.Distance(leech.GlobalPosition).ShouldBeInRange(0f, leech.BodyRadius + LeechEnemyLogic.LATCH_GAP);

        // 船が動けば、一緒に動く
        Vector2 before = leech.GlobalPosition;
        _ship.Position += new Vector2(30f, -20f);
        Run(leech, 0.02f);
        (leech.GlobalPosition - before).DistanceTo(new Vector2(30f, -20f)).ShouldBeLessThan(0.5f);

        // 倒されたら奪われなくなる
        leech.RemoveSelf();
        float damage = _damage;
        Run(leech, 0.5f);
        _damage.ShouldBe(damage);
    }
}
