namespace EternalJourney.Ship.State;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.Traits;
using EternalJourney.Enemy;
using Godot;
using Shouldly;

/// <summary>
/// 船体の回復を知らせる粒
/// </summary>
public class ShipRepairTest : TestClass
{
    public ShipRepairTest(Node testScene) : base(testScene) { }

    [Test]
    public void MotesFollowTheHpThatWasReallyRestored()
    {
        using var battleRepo = new BattleRepo();
        using var appRepo = new AppRepo();
        using var progress = new ProgressRepo(new SaveRepo(), appRepo);
        var ship = new BossSceneTestShip { Status = new Status { MaxDur = 100f, CurrentDur = 50f } };
        var motes = new List<int>();
        var logic = new ShipLogic();
        logic.Set(ship as IShip);
        logic.Set(battleRepo as IBattleRepo);
        logic.Set(progress as IProgressRepo);
        LogicBlock.Binding binding = logic.Bind();
        binding.OnOutput((in ShipLogic.Output.Repaired output) => motes.Add(output.Motes));
        logic.Start<ShipState.Alive>();

        // 少しずつの回復は、粒1つ分がたまってから出す
        battleRepo.RequestShipHeal(ShipState.Alive.HP_PER_MOTE * 0.6f);
        motes.ShouldBeEmpty();
        battleRepo.RequestShipHeal(ShipState.Alive.HP_PER_MOTE * 0.6f);
        motes.ShouldBe(Enumerable.Repeat(1, 1));

        // 大きな回復は一度にたくさん。満タンを超えた分は出さない
        battleRepo.RequestShipHeal(1000f);
        motes.Count.ShouldBe(2);
        motes[1].ShouldBeInRange(4, 5);
        battleRepo.RequestShipHeal(1000f);
        motes.Count.ShouldBe(2);

        binding.Dispose();
        logic.Dispose();
        ship.Free();
    }
}
