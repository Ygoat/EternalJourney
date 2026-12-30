namespace EternalJourney.Enemy.Lancer;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Enemy.Lancer.State;
using EternalJourney.Enemy.Standard;
using EternalJourney.Ship;
using Godot;

/// <summary>
/// 光線砲型エネミーインターフェース
/// </summary>
public interface ILancerEnemy : IStandardEnemy
{
    /// <summary>
    /// 船体の縁からこの距離に入ったら溜め始める（px）
    /// </summary>
    float FireRange { get; }

    /// <summary>
    /// 力を溜める時間（秒）
    /// </summary>
    float ChargeDuration { get; }

    /// <summary>
    /// レーザーの照射時間（秒）
    /// </summary>
    float BeamDuration { get; }

    /// <summary>
    /// 撃ってから次に溜め始めるまでの時間（秒）
    /// </summary>
    float CoolDuration { get; }

    /// <summary>
    /// レーザーの攻撃力（1秒あたり）
    /// </summary>
    float BeamAtk { get; }
}

/// <summary>
/// 光線砲型エネミー。移動・被弾は StandardEnemy のまま、溜めとレーザーだけを持つ
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class LancerEnemy : StandardEnemy, ILancerEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ILancerEnemyLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    [Export]
    public float FireRange { get; set; } = 330f;

    [Export]
    public float ChargeDuration { get; set; } = 2.6f;

    [Export]
    public float BeamDuration { get; set; } = 0.9f;

    [Export]
    public float CoolDuration { get; set; } = 3.5f;

    [Export]
    public float BeamAtk { get; set; } = 80f;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 溜めの光・予告線・レーザー
    /// </summary>
    [Node]
    public LancerBeam Beam { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 狙っている部位（溜めも照射もしていない間は null）
    /// </summary>
    private Marker2D? _target;

    public override void Setup()
    {
        base.Setup();
        Logic = new LancerEnemyLogic();
        Logic.Set(this as ILancerEnemy);
        Binding = Logic.Bind();
    }

    public override void OnResolved()
    {
        base.OnResolved();
        Logic.Set(BattleRepo);
        Logic.Set(EntityTable.Get<IShip>(0)!);
        Binding
            .OnOutput((in LancerEnemyLogic.Output.Charge output) => Beam.SetCharge(output.Ratio))
            .OnOutput((in LancerEnemyLogic.Output.Beam output) => Beam.SetFiring(output.Active));
        Logic.Start<LancerEnemyState.Idle>();
    }

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);
        // 状態異常で遅くなっている間は、溜めも遅くなる
        Logic.Input(new LancerEnemyLogic.Input.PhysicsProcess((float)delta * MoveSpeedFactor));
        if (!Beam.IsActive)
        {
            _target = null;
            return;
        }
        // 狙いを付けてから撃ち終えるまで、同じ部位を狙い続ける
        _target ??= EntityTable.Get<IShip>(0)!.NearestTargetMarker(GlobalPosition);
        // レーザーは船体の縁（シールド）で止まる
        Beam.AimAt(ShieldPoint(_target.GlobalPosition));
    }

    private Vector2 ShieldPoint(Vector2 aim) => EntityTable.Get<IShip>(0)!.Hull.EntryPoint(GlobalPosition, aim);

    public override void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle)
    {
        base.Spawn(spawnGlobalPosition, spawnGlobalAngle);
        Logic.Input(new LancerEnemyLogic.Input.Spawned());
    }

    public override void RemoveSelf()
    {
        Logic.Input(new LancerEnemyLogic.Input.Removed());
        base.RemoveSelf();
    }
}
