namespace EternalJourney.Pickup.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Research;
using Godot;
using Shouldly;

public class PickupLogicTest : TestClass
{
    public PickupLogicTest(Node testScene) : base(testScene) { }

    private static readonly Rect2 AREA = new(0f, 0f, 720f, 1280f);

    private Vector2 _position;
    private readonly List<string> _events = new();

    private PickupLogic Create(BattleRepo repo, Pickup pickup)
    {
        _events.Clear();
        var logic = new PickupLogic();
        logic.Set<IBattleRepo>(repo);
        logic.Set<IPickup>(pickup);
        var binding = logic.Bind();
        binding
            .OnOutput((in PickupLogic.Output.Appeared o) => { _position = o.GlobalPosition; _events.Add(o.Bounced ? "bounce" : "scatter"); })
            .OnOutput((in PickupLogic.Output.Move o) => _position += o.PositionDelta)
            .OnOutput((in PickupLogic.Output.Collected _) => _events.Add("collected"));
        logic.Start<PickupState.Idle>();
        return logic;
    }

    private static void Run(PickupLogic logic, float seconds)
    {
        for (float t = 0f; t < seconds; t += 1f / 60f)
        {
            logic.Input(new PickupLogic.Input.PhysicsProcess(1.0 / 60.0));
        }
    }

    [Test]
    public void EnemyKilledInTheLowerHalfThrowsItsDropsToTheUpperPart()
    {
        using var repo = new BattleRepo();
        var pickup = new Pickup();
        PickupLogic logic = Create(repo, pickup);

        logic.Input(new PickupLogic.Input.Drop(new Vector2(600f, 1100f), new LootPiece(1f, PickupSize.Small), Vector2.Zero, AREA));
        string.Join(",", _events).ShouldBe("bounce");

        // 飛んでいる間は、船の上を通っても・パルスに触れても上まで飛ぶ
        Run(logic, 0.3f);
        logic.Input(new PickupLogic.Input.ShipTouched());
        logic.Input(new PickupLogic.Input.PulseTouched());
        logic.State.ShouldBeOfType<PickupState.Bouncing>();
        Run(logic, 0.7f);

        logic.State.ShouldBeOfType<PickupState.Drifting>();
        _position.Y.ShouldBeLessThan(AREA.GetCenter().Y - 200f);

        // 上に着いたら、パルスで引き寄せられて回収できる
        logic.Input(new PickupLogic.Input.PulseTouched());
        logic.State.ShouldBeOfType<PickupState.Attracted>();
        logic.Input(new PickupLogic.Input.ShipTouched());
        repo.Scrap.Value.ShouldBe(1);
        string.Join(",", _events).ShouldBe("bounce,collected");
        logic.Dispose();
        pickup.Free();
    }

    [Test]
    public void EnemyKilledInTheUpperHalfOnlyScattersNearby()
    {
        using var repo = new BattleRepo();
        var pickup = new Pickup();
        PickupLogic logic = Create(repo, pickup);

        var from = new Vector2(300f, 200f);
        logic.Input(new PickupLogic.Input.Drop(from, new LootPiece(4f, PickupSize.Large), new Vector2(1f, -1f), AREA));
        string.Join(",", _events).ShouldBe("scatter");
        Run(logic, 0.3f);
        logic.State.ShouldBeOfType<PickupState.Drifting>();
        _position.DistanceTo(from).ShouldBeLessThan(60f);

        logic.Input(new PickupLogic.Input.ShipTouched());
        repo.Scrap.Value.ShouldBe(4);
        logic.Dispose();
        pickup.Free();
    }

    [Test]
    public void BounceLandsInsideTheScreen()
    {
        foreach (float x in new[] { -80f, 0f, 360f, 720f, 800f })
        {
            foreach (float s in new[] { -1f, 0f, 1f })
            {
                PickupFlight flight = PickupFlight.Plan(new Vector2(x, 1300f), AREA, new Vector2(s, s));
                flight.Bounced.ShouldBeTrue();
                flight.Landing.X.ShouldBeInRange(30f, 690f);
                flight.Landing.Y.ShouldBeInRange(200f, 440f);
                flight.At(0f).ShouldBe(flight.From);
                flight.At(flight.Duration).DistanceTo(flight.Landing).ShouldBeLessThan(0.01f);
            }
        }
    }

    [Test]
    public void EnergyCoreFillsSpWithTheResearchBonus()
    {
        using var repo = new BattleRepo();
        var pickup = new Pickup { Kind = PickupKind.Energy };
        PickupLogic logic = Create(repo, pickup);

        logic.Input(new PickupLogic.Input.Drop(new Vector2(300f, 200f), new LootPiece(5f, PickupSize.Small), Vector2.Zero, AREA));
        repo.SpPercent.ShouldBe(0f);
        logic.Input(new PickupLogic.Input.PulseTouched());
        logic.Input(new PickupLogic.Input.ShipTouched());
        repo.SpPercent.ShouldBe(5f, 0.001f);
        repo.Scrap.Value.ShouldBe(0);
        logic.Dispose();
        pickup.Free();

        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.SpGainUp, ResearchRarity.Common));
        repo.AddEnergy(10f);
        repo.SpPercent.ShouldBeGreaterThan(15f);
        repo.AddEnergy(1000f);
        repo.SpPercent.ShouldBe(100f);

        // 奪われても 0 より下にはならない
        repo.DrainEnergy(30f);
        repo.SpPercent.ShouldBe(70f, 0.001f);
        repo.DrainEnergy(1000f);
        repo.SpPercent.ShouldBe(0f);
    }

    /// <summary>
    /// リペアコアは、集めたときに船を直す
    /// </summary>
    [Test]
    public void RepairCoreHealsTheShip()
    {
        using var repo = new BattleRepo();
        var pickup = new Pickup { Kind = PickupKind.Repair };
        PickupLogic logic = Create(repo, pickup);
        float healed = 0f;
        repo.ShipHealRequested += amount => healed += amount;

        logic.Input(new PickupLogic.Input.Drop(new Vector2(300f, 200f), new LootPiece(30f, PickupSize.Small), Vector2.Zero, AREA));
        healed.ShouldBe(0f);
        logic.Input(new PickupLogic.Input.PulseTouched());
        logic.Input(new PickupLogic.Input.ShipTouched());
        healed.ShouldBe(30f);
        repo.Scrap.Value.ShouldBe(0);
        repo.SpPercent.ShouldBe(0f);
        logic.Dispose();
        pickup.Free();
    }
}
