namespace EternalJourney.Enemy.Standard;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.Collections;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Bullet.Base;
using EternalJourney.Cores.Consts;
using EternalJourney.Enemy.Base;
using EternalJourney.Enemy.Standard.State;
using EternalJourney.Enemy.Strategies.Movement;
using EternalJourney.Ship;
using EternalJourney.Weapon.Standard;
using Godot;

/// <summary>
/// スタンダードエネミーインタフェース
/// </summary>
public interface IStandardEnemy : IBaseEnemy
{
    /// <summary>
    /// スコア値
    /// </summary>
    int ScoreValue { get; }

    /// <summary>
    /// 体当たりの攻撃力（0 なら体当たりしない）
    /// </summary>
    float RamAtk { get; }

    /// <summary>
    /// 船体の縁からこの距離まで近づいたら体当たりする（px）
    /// </summary>
    float RamDistance { get; }

    /// <summary>
    /// 機体の半径（px。船体に重ならないようによけるときに使う）
    /// </summary>
    float BodyRadius { get; }

    /// <summary>
    /// 船体に取り付くか（よけずに、縁で止まる）
    /// </summary>
    bool GrabsHull { get; }

    /// <summary>
    /// 部位の残り耐久の合計（部位のない敵は 0。ボスのゲージに足す）
    /// </summary>
    float PartsDur { get; }

    /// <summary>
    /// 部位の最大耐久の合計
    /// </summary>
    float PartsMaxDur { get; }
}

/// <summary>
/// スタンダードエネミークラス
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class StandardEnemy : BaseEnemy, IStandardEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    /// <summary>
    /// エネミーロジック
    /// </summary>
    public IStandardEnemyLogic StandardEnemyLogic { get; set; } = default!;

    /// <summary>
    /// エネミーロジックバインド
    /// </summary>
    public LogicBlock.Binding StandardEnemyBinding { get; set; } = default!;

    [Dependency] public EntityTable<int> EntityTable => this.DependOn<EntityTable<int>>();

    /// <summary>
    /// 移動戦略
    /// </summary>
    private IMovementStrategy _movementStrategy = new LinearMovementStrategy();

    /// <summary>
    /// 経過時間
    /// </summary>
    private float _elapsedTime;

    private const float BodyRotationSpeed = 0.03f;

    /// <summary>
    /// スコア値
    /// </summary>
    [Export]
    public int ScoreValue { get; set; } = 10;

    /// <summary>
    /// 体当たりの攻撃力（0 なら体当たりしない）
    /// </summary>
    [Export]
    public float RamAtk { get; set; }

    /// <summary>
    /// 船体の縁からこの距離まで近づいたら体当たりする（px）
    /// </summary>
    [Export]
    public float RamDistance { get; set; } = 14f;

    /// <summary>
    /// 機体の半径（px）
    /// </summary>
    [Export]
    public float BodyRadius { get; set; } = 28f;

    public virtual bool GrabsHull => false;

    public virtual float PartsDur => 0f;

    public virtual float PartsMaxDur => 0f;

    /// <summary>
    /// 搭載武器一覧（子ノードから動的に検出する。名前・数は自由）
    /// </summary>
    private List<IStandardWeapon> _weapons = new();
    #endregion State

    #region Exports
    /// <summary>
    /// 移動戦略リソース
    /// </summary>
    [Export]
    public EnemyMovementStrategyResource? MovementStrategyResource { get; set; }

    /// <summary>
    /// 標的対象位置
    /// </summary>
    public Vector2 TargetPosition { get; set; } = default!;

    /// <summary>
    /// 進行方向
    /// </summary>
    public Vector2 Direction { get; set; } = default!;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// エネミー画像
    /// </summary>
    [Node]
    public ISprite2D Sprite2D { get; set; } = default!;

    /// <summary>
    /// 損傷表現（ヒビ・黒煙）
    /// </summary>
    [Node("%EnemyDamageVisual")]
    public EnemyDamageVisual DamageVisual { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public override void OnReady()
    {
        base.OnReady();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public override void Setup()
    {
        base.Setup();

        // エネミーロジック
        StandardEnemyLogic = new StandardEnemyLogic();
        StandardEnemyLogic.Set(this as IStandardEnemy);
        // エネミーロジックバインド
        StandardEnemyBinding = StandardEnemyLogic.Bind();
        // コリジョンレイヤをエネミーに設定
        CollisionLayer = CollisionEntity.Enemy;
        // コリジョンマスクを船と弾丸に設定
        CollisionMask = CollisionEntity.Ship | CollisionEntity.PlayerBullet;

        TopLevel = true;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public override void OnResolved()
    {
        base.OnResolved();

        // DI解決後に依存を設定
        StandardEnemyLogic.Set(BattleRepo);
        StandardEnemyLogic.Set(EntityTable.Get<IShip>(0)!);
        // 子ノードから武器を動的検出（名前・数は自由）
        _weapons = GetChildren().OfType<IStandardWeapon>().ToList();
        foreach (var weapon in _weapons)
        {
            // WeaponのターゲットをShipに設定
            weapon.SetTargetMask(CollisionEntity.Ship);
            // 敵所有フラグを設定
            weapon.SetPlayerOwned(false);
        }

        StandardEnemyBinding
            .OnOutput((in StandardEnemyLogic.Output.StartInvade output) =>
            {
                // スポーン時の位置を設定
                GlobalPosition = output.SpawnGlobalPosition;
                // 隊形を崩さないよう、目標も先頭からのずれと同じだけずらす（全員が平行に進む）
                // （先頭から見ていちばん近い部位を、隊の全員が共有する）
                TargetPosition = EntityTable.Get<IShip>(0)!.AimPointFrom(GlobalPosition - FormationOffset);
                Vector2 target = TargetPosition + FormationOffset;
                Direction = target - GlobalPosition;
                _movementStrategy.SetFormation(GroupIndex, GroupSize, EntityTable.Get<IShip>(0)!.Hull.Center);
                // 目標が決まってから移動戦略を初期化する（初回はプールから出た時点で目標が未設定のため）
                _movementStrategy.Initialize(target);
                // エネミーの向きを設定
                Rotation = output.SpawnGlobalAngle;
                SetPhysicsProcess(true);
            })
            .OnOutput((in StandardEnemyLogic.Output.CurrentDurChange output) =>
            {
                // 耐久が減ったら一瞬白く光らせて、命中の手ごたえを出す
                if (output.CurrentDur < Status.CurrentDur)
                {
                    HitFlash();
                }
                Status.CurrentDur = output.CurrentDur;
            })
            .OnOutput((in StandardEnemyLogic.Output.Move output) =>
            {
                Move(output.NextPositionDelta);
            })
            .OnOutput((in StandardEnemyLogic.Output.DamageStageChanged output) =>
            {
                DamageVisual.SetStage(output.Stage);
            })
            .OnOutput((in StandardEnemyLogic.Output.Destroyed _) =>
            {
                CallDeferred(nameof(RemoveSelf));
            });
        // エリアエンターイベント設定
        AreaEntered += OnAreaEntered;
        // エネミーロジック初期状態開始
        StandardEnemyLogic.Start<StandardEnemyState.SpawnWait>();
    }

    /// <summary>
    /// プールから取得された時のコールバック（IPoolable実装）
    /// </summary>
    public override void OnAcquired()
    {
        base.OnAcquired();

        // 経過時間をリセット
        _elapsedTime = 0f;

        // 移動戦略を毎回新規生成（プール内での状態共有を避けるため）
        _movementStrategy = MovementStrategyResource?.CreateStrategy() ?? new LinearMovementStrategy();
        _movementStrategy.Initialize(TargetPosition);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="delta"></param>
    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);

        // 経過時間を更新
        _elapsedTime += (float)delta;

        // 船体を、いちばん近いターゲットマーカーに向けて回転
        IShip? ship = EntityTable.Get<IShip>(0);
        if (ship != null)
        {
            Vector2 dir = GlobalPosition.DirectionTo(ship.AimPointFrom(GlobalPosition));
            GlobalRotation = Mathf.LerpAngle(GlobalRotation, dir.Angle(), BodyRotationSpeed);
        }

        // PhysicsProcess入力（移動戦略を使用）
        StandardEnemyLogic.Input(new StandardEnemyLogic.Input.PhysicsProcess(
            Direction,
            Status.Spd * MoveSpeedFactor,
            _elapsedTime,
            _movementStrategy,
            GlobalPosition,
            GetViewportRect()));
    }

    /// <summary>
    /// エリアエンターイベントファンクション
    /// </summary>
    /// <param name="area"></param>
    public void OnAreaEntered(Area2D area)
    {
        // 自分の撃った弾（ハッキング中）には当たらない
        if (area is IBaseBullet baseBullet && baseBullet.Shooter != this)
        {
            StandardEnemyLogic.Input(new StandardEnemyLogic.Input.BulletHit(baseBullet));
        }
        // TakeDamage入力
    }

    /// <summary>
    /// 敵スポーン
    /// </summary>
    /// <summary>
    /// 命中時に機体を一瞬白く光らせる
    /// </summary>
    private void HitFlash()
    {
        _hitFlash?.Kill();
        _hitFlash = CreateTween();
        _hitFlash.TweenMethod(Callable.From<float>(v => Sprite2D.SelfModulate = new Color(1f + 2f * v, 1f + 2f * v, 1f + 2f * v)), 1f, 0f, 0.1f);
    }

    /// <summary>
    /// 移動戦略の決めたぶんだけ動く
    /// </summary>
    protected virtual void Move(Vector2 delta) => GlobalPosition += delta;

    /// <summary>
    /// 命中時の発光（重なったら止めてやり直す）
    /// </summary>
    private Tween? _hitFlash;

    public override void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle)
    {
        // TargetDiscover入力
        StandardEnemyLogic.Input(new StandardEnemyLogic.Input.Spawn(spawnGlobalPosition, spawnGlobalAngle));
    }

    /// <summary>
    /// スタン開始：移動を停止する
    /// </summary>
    protected override void OnStunStart() => SetPhysicsProcess(false);

    /// <summary>
    /// スタン終了：移動を再開する
    /// </summary>
    protected override void OnStunEnd() => SetPhysicsProcess(true);

    protected override void OnDepletedWhileStunned() => StandardEnemyLogic.Input(new StandardEnemyLogic.Input.Depleted());

    /// <summary>
    /// 自インスタンスをツリーから一時的に取り除く
    /// ※インスタンスは完全には削除されない
    /// </summary>
    public override void RemoveSelf()
    {
        // 親ノードを取得してから、子である自ノードを削除する
        GetParent().RemoveChild(this);
        // エネミーの初期化
        InitializeEnemy();
        // 物理処理無効化
        SetPhysicsProcess(false);
        // シグナル出力
        EmitSignal(BaseEnemy.SignalName.Removed, this);
    }

    // 注意: プールに返却するたびにツリーから外れるため、OnExitTree では Logic / Binding を Dispose しない。

    /// <summary>
    /// エネミー初期化
    /// </summary>
    public void InitializeEnemy()
    {
        // グローバル座標の初期化
        GlobalPosition = new Vector2(0, 0);
        // 方向を初期化
        Direction = new Vector2(0, 0);
        // 耐久値を回復
        Status.CurrentDur = Status.MaxDur;
        // 状態異常解除
        StatusEffectReceiverManager.RemoveAll();
        // 経過時間リセット
        _elapsedTime = 0f;
        // 移動戦略リセット
        _movementStrategy.Reset();
    }
}
