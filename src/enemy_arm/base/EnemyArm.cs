namespace EternalJourney.EnemyArm.Base;

using Chickensoft.AutoInject;
using Chickensoft.Collections;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Enemy.Base;
using EternalJourney.EnemyArm.Base.State;
using EternalJourney.Ship;
using Godot;

/// <summary>
/// 敵の兵装インターフェース
/// </summary>
public interface IEnemyArm : INode2D
{
    /// <summary>
    /// 出現してから最初に溜め始めるまでの時間（秒）
    /// </summary>
    float FirstDelay { get; }

    /// <summary>
    /// 溜めの時間（秒）
    /// </summary>
    float ChargeDuration { get; }

    /// <summary>
    /// 照射の時間（秒）
    /// </summary>
    float FireDuration { get; }

    /// <summary>
    /// 撃ってから次に溜め始めるまでの時間（秒）
    /// </summary>
    float CoolDuration { get; }

    /// <summary>
    /// 攻撃力（当て続けたときの1秒あたり）
    /// </summary>
    float Atk { get; }

    /// <summary>
    /// 船に当てない間か（持ち主が混乱しているとき）
    /// </summary>
    bool IsHarmless { get; }

    /// <summary>
    /// 今の向きで撃ったとき、船体に当たる位置（届かなければ null）
    /// </summary>
    Vector2? StruckPoint();

    /// <summary>
    /// 持ち主が出現した
    /// </summary>
    void Activate();

    /// <summary>
    /// 持ち主がいなくなった
    /// </summary>
    void Deactivate();

    /// <summary>
    /// 時間を進める
    /// </summary>
    /// <param name="delta">経過時間（秒。持ち主が遅くなっているぶん短い）</param>
    void Advance(float delta);
}

/// <summary>
/// 敵の兵装の基底（溜める → 照射する → 休む、を繰り返す）。敵の子ノードに置き、持ち主が時間を進める。
/// 狙い方・当たり方・見た目は派生クラスが決める
/// </summary>
[Meta(typeof(IAutoNode))]
public abstract partial class EnemyArm : Node2D, IEnemyArm
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IEnemyArmLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    [Export]
    public float FirstDelay { get; set; } = 2f;

    [Export]
    public float ChargeDuration { get; set; } = 1.4f;

    [Export]
    public float FireDuration { get; set; } = 1.8f;

    [Export]
    public float CoolDuration { get; set; } = 4f;

    [Export]
    public float Atk { get; set; } = 40f;
    #endregion Exports

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    [Dependency]
    public EntityTable<int> EntityTable => this.DependOn<EntityTable<int>>();
    #endregion Dependencies

    public virtual bool IsHarmless => GetParent() is IBaseEnemy { IsConfused: true };

    /// <summary>
    /// 船体の輪郭
    /// </summary>
    protected ShipHull Hull => EntityTable.Get<IShip>(0)!.Hull;

    /// <summary>
    /// 照射の進み具合（0〜1。撃っていない間は 0）
    /// </summary>
    private float _progress;

    public void Setup()
    {
        Logic = new EnemyArmLogic();
        Logic.Set(this as IEnemyArm);
        Binding = Logic.Bind();
    }

    public virtual void OnResolved()
    {
        Logic.Set(BattleRepo);
        Binding
            .OnOutput((in EnemyArmLogic.Output.Charge output) =>
            {
                _progress = 0f;
                ShowCharge(output.Ratio);
            })
            .OnOutput((in EnemyArmLogic.Output.Firing output) => ShowFiring(output.Active))
            .OnOutput((in EnemyArmLogic.Output.Progress output) => _progress = output.Ratio);
        Logic.Start<EnemyArmState.Idle>();
    }

    public void Activate() => Logic.Input(new EnemyArmLogic.Input.Spawned());

    public void Deactivate() => Logic.Input(new EnemyArmLogic.Input.Removed());

    public void Advance(float delta)
    {
        Aim(_progress, delta);
        Logic.Input(new EnemyArmLogic.Input.PhysicsProcess(delta));
    }

    public abstract Vector2? StruckPoint();

    /// <summary>
    /// 狙いを付ける
    /// </summary>
    /// <param name="progress">照射の進み具合（0〜1）</param>
    /// <param name="delta">経過時間（秒）</param>
    protected abstract void Aim(float progress, float delta);

    /// <summary>
    /// 溜めの表示（0 で消す）
    /// </summary>
    protected abstract void ShowCharge(float ratio);

    /// <summary>
    /// 照射の表示
    /// </summary>
    protected abstract void ShowFiring(bool active);

    // 注意: 持ち主ごとプールに返却されるたびにツリーから外れるため、OnExitTree では Logic / Binding を Dispose しない。
}
