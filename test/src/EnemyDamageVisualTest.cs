namespace EternalJourney.Enemy.Base;

using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Enemy;
using Godot;
using Shouldly;

/// <summary>
/// 敵の損傷表現（段階に応じて、機体の材質と煙が変わる）
/// </summary>
public class EnemyDamageVisualTest : TestClass
{
    private Sprite2D _hull = default!;

    private EnemyDamageVisual _visual = default!;

    public EnemyDamageVisualTest(Node testScene) : base(testScene) { }

    [Setup]
    public void Setup()
    {
        _hull = new Sprite2D();
        _visual = GD.Load<PackedScene>("res://src/enemy/base/EnemyDamageVisual.tscn").Instantiate<EnemyDamageVisual>();
        _hull.AddChild(_visual);
        TestScene.AddChild(_hull);
    }

    [Cleanup]
    public void Cleanup() => _hull.QueueFree();

    [Test]
    public void EachStageLooksWorseThanTheLast()
    {
        _hull.Material.ShouldBeNull();

        _visual.SetStage(EnemyDamageStage.Cracked);
        int variant = _visual.CrackedMaterials.IndexOf(_hull.Material);
        variant.ShouldBeGreaterThanOrEqualTo(0);
        _visual.Smoke!.Emitting.ShouldBeFalse();

        // 大破寸前では、同じ向きの傷のまま広がる
        _visual.SetStage(EnemyDamageStage.Critical);
        _visual.CriticalMaterials.IndexOf(_hull.Material).ShouldBe(variant);
        _visual.Smoke.Emitting.ShouldBeTrue();
    }

    /// <summary>
    /// 回復した敵や、プールから出し直した敵には、前の傷が残らない
    /// </summary>
    [Test]
    public void DamageDisappearsWhenTheHullIsWhole()
    {
        _visual.SetStage(EnemyDamageStage.Critical);
        _visual.SetStage(EnemyDamageStage.Intact);
        _hull.Material.ShouldBeNull();
        _visual.Smoke!.Emitting.ShouldBeFalse();
    }

    [Test]
    public void TheTwoStagesHaveTheSameVariants()
    {
        _visual.CrackedMaterials.Count.ShouldBeGreaterThan(1);
        _visual.CriticalMaterials.Count.ShouldBe(_visual.CrackedMaterials.Count);
        for (int i = 0; i < _visual.CrackedMaterials.Count; i++)
        {
            Flip(_visual.CriticalMaterials[i]).ShouldBe(Flip(_visual.CrackedMaterials[i]));
        }
    }

    private static Vector2 Flip(Material material) => ((ShaderMaterial)material).GetShaderParameter("flip").AsVector2();
}
