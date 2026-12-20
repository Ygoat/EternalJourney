namespace EternalJourney.Ship;

using Chickensoft.AutoInject;
using Chickensoft.LogicBlocks;
using Chickensoft.Collections;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.BaseEntity;
using EternalJourney.Cores.Consts;
using EternalJourney.Ship.State;
using Godot;

/// <summary>
/// 宇宙船インターフェース
/// </summary>
public interface IShip : IBaseEntity
{
    /// <summary>
    /// 敵ターゲットマーカ―
    /// </summary>
    public IMarker2D EnemyTargetMarker { get; set; }

    /// <summary>
    /// 宇宙船の中心マーカー
    /// </summary>
    public IMarker2D CenterMarker { get; set; }
};

/// <summary>
/// 宇宙船クラス
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Ship : BaseEntity, IShip
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    /// <summary>
    /// 船ロジック
    /// </summary>
    public IShipLogic ShipLogic { get; set; } = default!;

    /// <summary>
    /// 船ロジックバインド
    /// </summary>
    public LogicBlock.Binding ShipBinding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    [Node]
    public IMarker2D EnemyTargetMarker { get; set; } = default!;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    [Node]
    public IMarker2D CenterMarker { get; set; } = default!;

    /// <summary>
    /// 舟のコリジョンシェイプ
    /// </summary>
    [Node]
    public ICollisionShape2D CollisionShape2D { get; set; } = default!;

    #endregion Nodes

    #region Dependencies
    /// <summary>
    /// エンティティテーブル
    /// </summary>
    [Dependency]
    public EntityTable<int> EntityTable => this.DependOn<EntityTable<int>>();

    /// <summary>
    /// バトルリポジトリ
    /// </summary>
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public override void Setup()
    {
        base.Setup();

        CollisionLayer = CollisionEntity.Ship;
        // 敵弾検知のためBulletを追加
        CollisionMask = CollisionEntity.Enemy | CollisionEntity.EnemyBullet;

        Status.MaxDur = 500f;
        Status.CurrentDur = 500f;

        ShipLogic = new ShipLogic();
        ShipLogic.Set(this as IShip);
        ShipBinding = ShipLogic.Bind();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public override void OnResolved()
    {
        base.OnResolved();

        EntityTable.Set(0, this);

        ShipLogic.Set(BattleRepo);
        ShipBinding
            .OnOutput((in ShipLogic.Output.HpChanged o) =>
                BattleRepo.NotifyShipHpChanged(o.CurrentHp, o.MaxHp))
            .OnOutput((in ShipLogic.Output.Dead _) =>
            {
                BattleRepo.NotifyGameOver();
            })
            .OnOutput((in ShipLogic.Output.BarrierChanged o) => SetBarrierVisible(o.Active));

        ShipLogic.Start<ShipState.Alive>();
    }

    /// <summary>
    /// バリア（船を包む光の膜）
    /// </summary>
    [Node]
    public Node2D Barrier { get; set; } = default!;

    private Tween? _barrierTween;

    /// <summary>
    /// バリアを広げて出し、ゆっくり脈打たせる／縮めて消す
    /// </summary>
    private void SetBarrierVisible(bool active)
    {
        _barrierTween?.Kill();
        if (!active)
        {
            _barrierTween = CreateTween();
            _barrierTween.TweenProperty(Barrier, "modulate:a", 0f, 0.25f);
            _barrierTween.TweenCallback(Callable.From(() => Barrier.Visible = false));
            return;
        }
        Barrier.Visible = true;
        Barrier.Modulate = Colors.White;
        Barrier.Scale = Vector2.One * 0.6f;
        _barrierTween = CreateTween();
        _barrierTween.TweenProperty(Barrier, "scale", Vector2.One, 0.25f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _barrierTween.TweenProperty(Barrier, "modulate:a", 0.75f, 0.6f);
        _barrierTween.TweenProperty(Barrier, "modulate:a", 1f, 0.6f);
        _barrierTween.SetLoops();
    }

    public void OnExitTree()
    {
        ShipBinding.Dispose();
        ((System.IDisposable)ShipLogic).Dispose();
    }
}
