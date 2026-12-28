namespace EternalJourney.Enemy.Barrage;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Enemy.Barrage.State;
using EternalJourney.Enemy.Standard;
using EternalJourney.Weapon.Standard;
using Godot;

/// <summary>
/// 弾幕型ボスインターフェース
/// </summary>
public interface IBarrageEnemy : IStandardEnemy
{
    /// <summary>
    /// 溜めの時間（秒）
    /// </summary>
    float ChargeDuration { get; }

    /// <summary>
    /// 撃ち続ける時間（秒）
    /// </summary>
    float FireDuration { get; }

    /// <summary>
    /// 砲口の回る速さ（度/秒）
    /// </summary>
    float SpinSpeed { get; }
}

/// <summary>
/// 弾幕型ボス。移動・被弾は StandardEnemy のまま、攻撃の時間割だけを持つ。子の武器を「輪」として使う
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BarrageEnemy : StandardEnemy, IBarrageEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IBarrageEnemyLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    [Export]
    public float ChargeDuration { get; set; } = 2.6f;

    [Export]
    public float FireDuration { get; set; } = 5.5f;

    [Export]
    public float SpinSpeed { get; set; } = 34f;

    /// <summary>
    /// 輪の弾1発の威力の倍率
    /// </summary>
    [Export]
    public float RingAtkMultiplier { get; set; } = 1f;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 溜めの光
    /// </summary>
    [Node]
    public ISprite2D ChargeGlow { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 輪状に撃つ武器（子ノードから拾う）
    /// </summary>
    private List<StandardWeapon> _rings = new();

    public override void Setup()
    {
        base.Setup();
        Logic = new BarrageEnemyLogic();
        Logic.Set(this as IBarrageEnemy);
        Binding = Logic.Bind();
    }

    public override void OnResolved()
    {
        base.OnResolved();
        _rings = GetChildren().OfType<StandardWeapon>().ToList();
        foreach (StandardWeapon ring in _rings)
        {
            ring.MountAtkMultiplier = RingAtkMultiplier;
        }
        Binding
            .OnOutput((in BarrageEnemyLogic.Output.RingsChanged output) =>
            {
                for (int i = 0; i < _rings.Count; i++)
                {
                    _rings[i].SetActive(i < output.Count);
                }
            })
            .OnOutput((in BarrageEnemyLogic.Output.Spin output) =>
            {
                for (int i = 0; i < _rings.Count; i++)
                {
                    _rings[i].Rotation += i % 2 == 0 ? output.Angle : -output.Angle;
                }
                // 機体も輪と一緒に回す
                Sprite2D.Rotation += output.Angle;
            })
            .OnOutput((in BarrageEnemyLogic.Output.Charge output) =>
            {
                ChargeGlow.Visible = output.Ratio > 0f;
                ChargeGlow.Scale = Vector2.One * (0.08f + 0.42f * output.Ratio);
                ChargeGlow.Modulate = new Color(0.85f, 0.5f, 1f, 0.25f + 0.6f * output.Ratio);
            });
        Logic.Start<BarrageEnemyState.Idle>();
    }

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);
        Logic.Input(new BarrageEnemyLogic.Input.PhysicsProcess(
            (float)delta * MoveSpeedFactor, Status.MaxDur > 0f ? Status.CurrentDur / Status.MaxDur : 0f));
    }

    public override void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle)
    {
        base.Spawn(spawnGlobalPosition, spawnGlobalAngle);
        Logic.Input(new BarrageEnemyLogic.Input.Spawned());
    }

    public override void RemoveSelf()
    {
        Logic.Input(new BarrageEnemyLogic.Input.Removed());
        base.RemoveSelf();
    }
}
