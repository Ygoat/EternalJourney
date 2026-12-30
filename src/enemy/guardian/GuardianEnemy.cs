namespace EternalJourney.Enemy.Guardian;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Enemy.Base;
using EternalJourney.Enemy.Guardian.State;
using EternalJourney.Enemy.Standard;
using Godot;

/// <summary>
/// 盾持ち型エネミーインターフェース
/// </summary>
public interface IGuardianEnemy : IStandardEnemy;

/// <summary>
/// 盾持ち型エネミー。移動・被弾は StandardEnemy のまま、盾の構えだけを持つ
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class GuardianEnemy : StandardEnemy, IGuardianEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IGuardianEnemyLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// 盾
    /// </summary>
    [Node]
    public EnemyShield Shield { get; set; } = default!;

    /// <summary>
    /// 盾が割れたときに飛び散る破片
    /// </summary>
    [Node]
    public CpuParticles2D Shards { get; set; } = default!;
    #endregion Nodes

    public override void Setup()
    {
        base.Setup();
        Logic = new GuardianEnemyLogic();
        Binding = Logic.Bind();
    }

    public override void OnResolved()
    {
        base.OnResolved();
        Binding
            .OnOutput((in GuardianEnemyLogic.Output.StanceChanged output) =>
            {
                DamageTakenScale = output.DamageTakenScale;
                DrawsFire = output.Guarding;
                Shield.SetActive(output.Guarding);
            })
            .OnOutput((in GuardianEnemyLogic.Output.Shattered _) => Shards.Restart());
        Logic.Start<GuardianEnemyState.Idle>();
    }

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);
        Logic.Input(new GuardianEnemyLogic.Input.PhysicsProcess(Status.MaxDur > 0f ? Status.CurrentDur / Status.MaxDur : 0f));
    }

    public override void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle)
    {
        base.Spawn(spawnGlobalPosition, spawnGlobalAngle);
        Logic.Input(new GuardianEnemyLogic.Input.Spawned());
    }

    public override void RemoveSelf()
    {
        Logic.Input(new GuardianEnemyLogic.Input.Removed());
        base.RemoveSelf();
    }
}
