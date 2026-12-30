namespace EternalJourney.Enemy.Leech;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Enemy.Leech.State;
using EternalJourney.Enemy.Standard;
using EternalJourney.Ship;
using Godot;

/// <summary>
/// 吸着型エネミーインターフェース
/// </summary>
public interface ILeechEnemy : IStandardEnemy
{
    /// <summary>
    /// 取り付いている間の攻撃力（1秒あたり）
    /// </summary>
    float BiteAtk { get; }

    /// <summary>
    /// 取り付いている間に奪う SP（1秒あたりの %）
    /// </summary>
    float SpDrain { get; }
}

/// <summary>
/// 吸着型エネミー。飛んでくるまでは StandardEnemy のまま、取り付いたら船体と一緒に動く
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class LeechEnemy : StandardEnemy, ILeechEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ILeechEnemyLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    [Export]
    public float BiteAtk { get; set; } = 6f;

    [Export]
    public float SpDrain { get; set; } = 2f;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 吸い取っている間の光と粒
    /// </summary>
    [Node]
    public INode2D Drain { get; set; } = default!;
    #endregion Nodes

    public override bool GrabsHull => true;

    /// <summary>
    /// 取り付いた場所（船体の中心から見た位置。取り付いていなければ null）
    /// </summary>
    private Vector2? _grip;

    public override void Setup()
    {
        base.Setup();
        Logic = new LeechEnemyLogic();
        Logic.Set(this as ILeechEnemy);
        Binding = Logic.Bind();
    }

    public override void OnResolved()
    {
        base.OnResolved();
        Logic.Set(BattleRepo);
        Logic.Set(EntityTable.Get<IShip>(0)!);
        Binding.OnOutput((in LeechEnemyLogic.Output.LatchChanged output) =>
        {
            ShipHull hull = EntityTable.Get<IShip>(0)!.Hull;
            _grip = output.Latched ? hull.ToLocal(GlobalPosition) : null;
            Drain.Visible = output.Latched;
        });
        Logic.Start<LeechEnemyState.Idle>();
    }

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);
        Logic.Input(new LeechEnemyLogic.Input.PhysicsProcess((float)delta));
        if (_grip is Vector2 grip)
        {
            GlobalPosition = EntityTable.Get<IShip>(0)!.Hull.ToGlobal(grip);
        }
    }

    /// <summary>
    /// 取り付いている間は、自分では動かない
    /// </summary>
    protected override void Move(Vector2 delta)
    {
        if (_grip == null)
        {
            base.Move(delta);
        }
    }

    public override void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle)
    {
        base.Spawn(spawnGlobalPosition, spawnGlobalAngle);
        Logic.Input(new LeechEnemyLogic.Input.Spawned());
    }

    public override void RemoveSelf()
    {
        Logic.Input(new LeechEnemyLogic.Input.Removed());
        base.RemoveSelf();
    }
}
