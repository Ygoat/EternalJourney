namespace EternalJourney.Enemy;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Enemy.Boss;
using EternalJourney.Enemy.Standard;
using Godot;
using Shouldly;

/// <summary>
/// 全ボスのシーン（動き回る範囲と、特別な兵装）
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "Cleanup で解放する")]
public class BossFleetSceneTest : TestClass
{
    public BossFleetSceneTest(Node testScene) : base(testScene) { }

    private const float STEP = 1f / 60f;

    /// <summary>
    /// 全ボスのシーン
    /// </summary>
    private static readonly string[] Scenes =
    {
        "06_BossEnemy", "11_BarrageBoss", "12_SummonerBoss", "13_CitadelBoss",
        "20_BurnerBoss", "21_MinerBoss", "22_PrismBoss", "23_StormBoss",
        "24_ReaperBoss", "25_PlagueBoss", "26_CannonBoss", "27_EmperorBoss",
    };

    /// <summary>
    /// 特別な兵装（レーザー・火炎・毒霧）を積んだボスのシーン
    /// </summary>
    private static readonly string[] Armed =
    {
        "20_BurnerBoss", "22_PrismBoss", "25_PlagueBoss", "26_CannonBoss", "27_EmperorBoss",
    };

    private BattleRepo _repo = default!;
    private AppRepo _appRepo = default!;
    private BossSceneTestHost _host = default!;
    private BossSceneTestShip _ship = default!;
    private float _damage;

    [Setup]
    public void Setup()
    {
        _repo = new BattleRepo();
        _appRepo = new AppRepo();
        _host = new BossSceneTestHost { BattleRepo = _repo, AppRepo = _appRepo };
        var markers = new Node2D { Position = new Vector2(360f, 640f) };
        markers.AddChild(new Marker2D());
        _host.AddChild(markers);
        _ship = new BossSceneTestShip { Position = new Vector2(360f, 640f), TargetMarkers = markers };
        _host.EntityTable.Set(0, _ship);
        TestScene.AddChild(_host);
        _damage = 0f;
        _repo.ShipDamageRequested += atk => _damage += atk;
    }

    [Cleanup]
    public void Cleanup()
    {
        _host.Free();
        _ship.Free();
        _repo.Dispose();
        _appRepo.Dispose();
    }

    private async Task<StandardEnemy> Spawn(string scene)
    {
        StandardEnemy boss = GD.Load<PackedScene>($"res://src/enemy/{scene}.tscn").Instantiate<StandardEnemy>();
        _host.AddChild(boss);
        await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        // 移動戦略はプールから出るときに作られる
        boss.OnAcquired();
        boss.ApplyBuff(EnemyBuff.None);
        boss.Spawn(new Vector2(360f, -120f), 0f);
        return boss;
    }

    [Test]
    public async Task EveryBossGoesAroundTheShipWithoutTouchingIt()
    {
        foreach (string scene in Scenes)
        {
            StandardEnemy boss = await Spawn(scene);
            var visited = new List<Vector2>();
            float closest = float.MaxValue;
            for (float t = 0f; t < 70f; t += STEP)
            {
                boss.OnPhysicsProcess(STEP);
                if (t > 6f)
                {
                    visited.Add(boss.GlobalPosition);
                }
                closest = Mathf.Min(closest, _ship.Hull.Distance(boss.GlobalPosition));
            }
            closest.ShouldBeGreaterThan(40f, scene);
            visited.ShouldAllBe(at => at.X > 40f && at.X < 680f && at.Y > 120f && at.Y < 1010f, scene);
            // 左右だけでなく、船の横より後ろまで回る
            (visited.Max(at => at.X) - visited.Min(at => at.X)).ShouldBeGreaterThan(230f, scene);
            visited.Max(at => at.Y).ShouldBeGreaterThan(620f, scene);
            boss.Free();
        }
    }

    [Test]
    public async Task SpecialArmsHurtTheShipAndStopWhenTheBossIsGone()
    {
        foreach (string scene in Armed)
        {
            StandardEnemy boss = await Spawn(scene);
            boss.ShouldBeAssignableTo<IBossEnemy>(scene);
            _damage = 0f;
            for (float t = 0f; t < 20f; t += STEP)
            {
                boss.OnPhysicsProcess(STEP);
            }
            _damage.ShouldBeGreaterThan(0f, scene);

            boss.RemoveSelf();
            float damage = _damage;
            for (float t = 0f; t < 5f; t += STEP)
            {
                boss.OnPhysicsProcess(STEP);
            }
            _damage.ShouldBe(damage, scene);
            boss.Free();
        }
    }
}
