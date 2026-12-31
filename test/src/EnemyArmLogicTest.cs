namespace EternalJourney.EnemyArm.Base.State;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.EnemyArm.Spray;
using EternalJourney.Ship;
using Godot;
using Shouldly;

public class EnemyArmLogicTest : TestClass
{
    public EnemyArmLogicTest(Node testScene) : base(testScene) { }

    private static readonly ShipHull Hull = new(new Vector2(360f, 640f), 0f, new Vector2(162f, 188f), 60f);

    private static readonly bool[] StillFiring = { true };

    private static readonly bool[] OneShot = { true, false };

    private static readonly bool[] TwoShots = { true, false, true, false };

    private sealed class Rig : System.IDisposable
    {
        public BattleRepo Repo { get; } = new();

        public EnemyArmStub Arm { get; }

        public EnemyArmLogic Logic { get; } = new();

        public LogicBlock.Binding Binding { get; }

        public float Damage { get; private set; }

        public List<Vector2> Struck { get; } = new();

        public List<bool> Firing { get; } = new();

        public List<float> Charge { get; } = new();

        public Rig(Vector2? struck, bool harmless = false)
        {
            Arm = new EnemyArmStub
            {
                FirstDelay = 1f,
                ChargeDuration = 0.5f,
                FireDuration = 2f,
                CoolDuration = 3f,
                Atk = 30f,
                Harmless = harmless,
                Struck = struck,
            };
            Repo.ShipDamageRequested += damage => Damage += damage;
            Repo.ShieldStruck += point => Struck.Add(point);
            Logic.Set(Arm as IEnemyArm);
            Logic.Set(Repo as IBattleRepo);
            Binding = Logic.Bind();
            Binding
                .OnOutput((in EnemyArmLogic.Output.Firing output) => Firing.Add(output.Active))
                .OnOutput((in EnemyArmLogic.Output.Charge output) => Charge.Add(output.Ratio));
            Logic.Start<EnemyArmState.Idle>();
        }

        public void Run(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds * 20f); i++)
            {
                Logic.Input(new EnemyArmLogic.Input.PhysicsProcess(0.05f));
            }
        }

        public void Dispose()
        {
            Binding.Dispose();
            ((System.IDisposable)Logic).Dispose();
            Repo.Dispose();
            Arm.Free();
        }
    }

    [Test]
    public void ChargesThenFiresThenRests()
    {
        using var rig = new Rig(new Vector2(360f, 452f));
        rig.Run(5f);
        // 出現するまでは動かない
        rig.Charge.ShouldBeEmpty();

        rig.Logic.Input(new EnemyArmLogic.Input.Spawned());
        rig.Run(0.9f);
        rig.Charge.ShouldBeEmpty();
        rig.Run(0.6f);
        rig.Charge.Max().ShouldBeGreaterThan(0.8f);
        rig.Damage.ShouldBe(0f);

        rig.Run(2.2f);
        rig.Firing.ShouldBe(OneShot);
        // 2秒 × 30/秒
        rig.Damage.ShouldBe(60f, 2f);
        rig.Struck.ShouldAllBe(point => point == new Vector2(360f, 452f));

        // 休んでから、また撃つ
        rig.Run(2f);
        rig.Firing.Count.ShouldBe(2);
        rig.Run(4f);
        rig.Firing.ShouldBe(TwoShots);
    }

    [Test]
    public void DoesNotHurtWhenItMissesOrTheOwnerIsConfused()
    {
        using var missed = new Rig(null);
        using var confused = new Rig(new Vector2(360f, 452f), harmless: true);
        foreach (Rig rig in new[] { missed, confused })
        {
            rig.Logic.Input(new EnemyArmLogic.Input.Spawned());
            rig.Run(8f);
            rig.Firing.ShouldContain(true);
            rig.Damage.ShouldBe(0f);
            rig.Struck.ShouldBeEmpty();
        }
    }

    [Test]
    public void StopsWhenTheOwnerIsGone()
    {
        using var rig = new Rig(new Vector2(360f, 452f));
        rig.Logic.Input(new EnemyArmLogic.Input.Spawned());
        rig.Run(2f);
        rig.Firing.ShouldBe(StillFiring);
        rig.Logic.Input(new EnemyArmLogic.Input.Removed());
        rig.Firing.ShouldBe(OneShot);
        float damage = rig.Damage;
        rig.Run(5f);
        rig.Damage.ShouldBe(damage);
    }

    [Test]
    public void BeamAndSprayOnlyReachTheHullWhenAimedAtIt()
    {
        var above = new Vector2(360f, 330f);
        Hull.RayHit(above, Vector2.Down, 1000f)!.Value.Y.ShouldBe(452f, 1.5f);
        Hull.RayHit(above, Vector2.Up, 1000f).ShouldBeNull();
        Hull.RayHit(above, Vector2.Down, 100f).ShouldBeNull();
        Hull.RayHit(above, Vector2.Right, 1000f).ShouldBeNull();

        SprayStrike.Find(Hull, above, Mathf.Pi / 2f, 44f, 200f).ShouldNotBeNull();
        // 届かない距離・そっぽを向いているときは当たらない
        SprayStrike.Find(Hull, above, Mathf.Pi / 2f, 44f, 90f).ShouldBeNull();
        SprayStrike.Find(Hull, above, -Mathf.Pi / 2f, 44f, 400f).ShouldBeNull();
        // 中心は外れていても、扇の端が触れれば当たる
        SprayStrike.Find(Hull, new Vector2(150f, 420f), Mathf.Pi / 2f, 44f, 200f).ShouldNotBeNull();
    }
}

/// <summary>
/// 当たり方を決め打ちした兵装（ツリーには入れない）
/// </summary>
public partial class EnemyArmStub : EnemyArm
{
    public Vector2? Struck { get; set; }

    public bool Harmless { get; set; }

    public override bool IsHarmless => Harmless;

    public override Vector2? StruckPoint() => Struck;

    protected override void Aim(float progress, float delta)
    {
    }

    protected override void ShowCharge(float ratio)
    {
    }

    protected override void ShowFiring(bool active)
    {
    }
}
