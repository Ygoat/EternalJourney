namespace EternalJourney.Enemy;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Enemy.Barrage;
using EternalJourney.Enemy.Barrage.State;
using EternalJourney.Enemy.Citadel.State;
using EternalJourney.Enemy.Summoner;
using EternalJourney.Enemy.Summoner.State;
using Godot;
using Shouldly;

/// <summary>
/// ステージごとのボスの攻撃の時間割
/// </summary>
public class BossLogicTest : TestClass
{
    public BossLogicTest(Node testScene) : base(testScene) { }

    [Test]
    public void BarrageRestsBetweenRingsAndAddsOneWhenWeakened()
    {
        var enemy = new BarrageEnemy { ChargeDuration = 2f, FireDuration = 5f, SpinSpeed = 90f };
        var logic = new BarrageEnemyLogic();
        logic.Set<IBarrageEnemy>(enemy);
        var rings = new List<int>();
        float spin = 0f;
        using var binding = logic.Bind();
        binding
            .OnOutput((in BarrageEnemyLogic.Output.RingsChanged o) => rings.Add(o.Count))
            .OnOutput((in BarrageEnemyLogic.Output.Spin o) => spin += o.Angle);
        logic.Start<BarrageEnemyState.Idle>();
        void Run(int frames, float hp)
        {
            for (int i = 0; i < frames; i++)
            {
                logic.Input(new BarrageEnemyLogic.Input.PhysicsProcess(0.1f, hp));
            }
        }

        // 出現するまでは何もしない
        Run(100, 1f);
        logic.State.ShouldBeOfType<BarrageEnemyState.Idle>();
        logic.Input(new BarrageEnemyLogic.Input.Spawned());
        Run(19, 1f);
        logic.State.ShouldBeOfType<BarrageEnemyState.Charging>();
        rings.ShouldAllBe(count => count == 0);

        Run(12, 1f);
        logic.State.ShouldBeOfType<BarrageEnemyState.Firing>();
        rings.Last().ShouldBe(1);
        spin.ShouldBeGreaterThan(1f);
        // 撃っている途中でも、弱ると輪が増える
        Run(1, 0.4f);
        rings.Last().ShouldBe(2);
        Run(50, 0.4f);
        logic.State.ShouldBeOfType<BarrageEnemyState.Charging>();
        rings.Last().ShouldBe(0);

        logic.Input(new BarrageEnemyLogic.Input.Removed());
        logic.State.ShouldBeOfType<BarrageEnemyState.Idle>();
        logic.Dispose();
        enemy.Free();
    }

    [Test]
    public void SummonerCallsReinforcementsOnlyWhileDefenceless()
    {
        var enemy = new SummonerEnemy { GuardDuration = 5f, SummonDuration = 4f };
        using var repo = new BattleRepo();
        var called = new List<EnemyKind>();
        repo.ReinforcementRequested += called.Add;
        var logic = new SummonerEnemyLogic();
        logic.Set<ISummonerEnemy>(enemy);
        logic.Set<IBattleRepo>(repo);
        float scale = 1f;
        using var binding = logic.Bind();
        binding.OnOutput((in SummonerEnemyLogic.Output.StanceChanged o) => scale = o.DamageTakenScale);
        logic.Start<SummonerEnemyState.Idle>();
        void Run(int frames, float hp)
        {
            for (int i = 0; i < frames; i++)
            {
                logic.Input(new SummonerEnemyLogic.Input.PhysicsProcess(0.1f, hp));
            }
        }

        logic.Input(new SummonerEnemyLogic.Input.Spawned());
        scale.ShouldBe(SummonerEnemyLogic.GUARD_SCALE);
        Run(49, 1f);
        called.ShouldBeEmpty();

        Run(38, 1f);
        logic.State.ShouldBeOfType<SummonerEnemyState.Summoning>();
        scale.ShouldBe(SummonerEnemyLogic.OPEN_SCALE);
        called.ShouldBe(new[] { EnemyKind.Swarm, EnemyKind.Kamikaze });

        // 弱ると、もう1回多く呼ぶ
        Run(5, 1f);
        called.Clear();
        Run(49, 0.3f);
        Run(45, 0.3f);
        called.Count.ShouldBe(3);
        logic.State.ShouldBeOfType<SummonerEnemyState.Guarding>();
        scale.ShouldBe(SummonerEnemyLogic.GUARD_SCALE);
        logic.Dispose();
        enemy.Free();
    }

    [Test]
    public void CitadelIsExposedOnlyAfterEveryPartBreaks()
    {
        var logic = new CitadelEnemyLogic();
        var armor = new List<CitadelEnemyLogic.Output.ArmorChanged>();
        using var binding = logic.Bind();
        binding.OnOutput((in CitadelEnemyLogic.Output.ArmorChanged o) => armor.Add(o));
        logic.Start<CitadelEnemyState.Idle>();

        logic.Input(new CitadelEnemyLogic.Input.Spawned());
        logic.Input(new CitadelEnemyLogic.Input.PartBroken(1));
        armor.Count.ShouldBe(1);
        armor[0].ShouldBe(new CitadelEnemyLogic.Output.ArmorChanged(false, CitadelEnemyLogic.ARMORED_SCALE));

        logic.Input(new CitadelEnemyLogic.Input.PartBroken(0));
        armor[1].ShouldBe(new CitadelEnemyLogic.Output.ArmorChanged(true, 1f));

        // 次に出てきたときは、また守られている
        logic.Input(new CitadelEnemyLogic.Input.Removed());
        logic.Input(new CitadelEnemyLogic.Input.Spawned());
        armor[2].Exposed.ShouldBeFalse();
        logic.Dispose();
    }
}
