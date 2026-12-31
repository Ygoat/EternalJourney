namespace EternalJourney.Enemy.Regenerator;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Enemy.Regenerator.State;
using EternalJourney.Enemy.Standard;
using Godot;

/// <summary>
/// 再生型エネミーインターフェース
/// </summary>
public interface IRegeneratorEnemy : IStandardEnemy;

/// <summary>
/// 再生型エネミー。移動・被弾は StandardEnemy のまま、傷の修復だけを持つ
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class RegeneratorEnemy : StandardEnemy, IRegeneratorEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IRegeneratorEnemyLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// 直している間に立ちのぼる粒
    /// </summary>
    [Node]
    public CpuParticles2D Motes { get; set; } = default!;
    #endregion Nodes

    public override void Setup()
    {
        base.Setup();
        Logic = new RegeneratorEnemyLogic();
        Binding = Logic.Bind();
    }

    public override void OnResolved()
    {
        base.OnResolved();
        Binding
            .OnOutput((in RegeneratorEnemyLogic.Output.MendingChanged output) => Motes.Emitting = output.Active)
            .OnOutput((in RegeneratorEnemyLogic.Output.Mended output) => Status.CurrentDur = output.CurrentDur);
        Logic.Start<RegeneratorEnemyState.Idle>();
    }

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);
        Logic.Input(new RegeneratorEnemyLogic.Input.PhysicsProcess((float)delta, Status.CurrentDur, Status.MaxDur));
    }

    public override void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle)
    {
        base.Spawn(spawnGlobalPosition, spawnGlobalAngle);
        Logic.Input(new RegeneratorEnemyLogic.Input.Spawned());
    }

    public override void RemoveSelf()
    {
        Logic.Input(new RegeneratorEnemyLogic.Input.Removed());
        base.RemoveSelf();
    }
}
