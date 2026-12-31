namespace EternalJourney.Bullet.Base;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Bullet.Strategies.Collision;
using EternalJourney.Bullet.Strategies.Movement;
using EternalJourney.Common.BaseEntity;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Common.Traits;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Pooling;
using Godot;

/// <summary>
/// ベース弾丸インターフェース
/// </summary>
public interface IBaseBullet : IBaseEntity
{
    /// <summary>
    /// 威力倍率（武器特性のチャージ等。射出時に設定され、取得時に 1 へ戻る）
    /// </summary>
    public float DamageMultiplier { get; set; }

    /// <summary>
    /// 船に当たったときの威力の割合（敵の砲ごとに決める。射出時に設定される）
    /// </summary>
    public float ShipDamageRate { get; set; }

    /// <summary>
    /// 撃った機体（自分の弾に当たらないよう除外する）
    /// </summary>
    public Node? Shooter { get; set; }

    /// <summary>
    /// 撃った船の武器（ダメージの内訳と、状態異常の蓄積に使う。敵の弾は null）
    /// </summary>
    public WeaponSource? Source { get; set; }

    /// <summary>
    /// 分身の弾か（研究の「分身弾」で生まれた。これ以上は分かれない）
    /// </summary>
    public bool IsClone { get; set; }

    /// <summary>
    /// ほかの敵に当たったときにうつす状態異常（誤射・混乱中の敵の弾だけ）
    /// </summary>
    public IReadOnlyList<StatusPayload> Payload { get; set; }

    /// <summary>
    /// ヒットシグナル
    /// </summary>
    public event BaseBullet.HitEventHandler Hit;

    /// <summary>
    /// 除去シグナル
    /// </summary>
    public event BaseBullet.RemovedEventHandler Removed;

    /// <summary>
    /// 弾丸射出
    /// </summary>
    /// <param name="shotGlobalPosition"></param>
    /// <param name="shotGlobalAngle"></param>
    public void Emit(Vector2 shotGlobalPosition, float shotGlobalAngle);

    /// <summary>
    /// 衝突ストラテジー
    /// </summary>
    public IBulletCollisionStrategy CollisionStrategy { get; set; }

    /// <summary>
    /// 特別な働き
    /// </summary>
    public BulletPerks Perks { get; }
}

/// <summary>
/// ベース弾丸クラス
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BaseBullet : BaseEntity, IBaseBullet, IPoolable
{
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>
    /// ヒットシグナル
    /// </summary>
    [Signal]
    public delegate void HitEventHandler();

    /// <summary>
    /// 自己除去イベント
    /// </summary>
    [Signal]
    public delegate void RemovedEventHandler(BaseBullet bullet);

    /// <summary>
    /// 移動方向
    /// </summary>
    public Vector2 Direction { get; set; } = new Vector2(1, 0);

    /// <summary>
    /// 移動ストラテジー
    /// </summary>
    public IBulletMovementStrategy MovementStrategy { get; set; } = new LinearBulletMovement();

    /// <summary>
    /// 衝突ストラテジー
    /// </summary>
    public IBulletCollisionStrategy CollisionStrategy { get; set; } = new NormalCollisionStrategy();

    /// <summary>
    /// 経過時間
    /// </summary>
    public float ElapsedTime { get; set; }

    /// <summary>
    /// 移動戦略リソース
    /// </summary>
    [Export]
    public BulletMovementStrategyResource? MovementStrategyResource { get; set; }

    /// <summary>
    /// 衝突戦略リソース
    /// </summary>
    [Export]
    public BulletCollisionStrategyResource? CollisionStrategyResource { get; set; }

    /// <summary>
    /// 特別な働き（未設定なら何もしない）
    /// </summary>
    [Export]
    public BulletPerks? PerkConfig { get; set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public BulletPerks Perks => PerkConfig ?? BulletPerks.None;

    public override void Setup()
    {
        TopLevel = true;
    }

    public override void OnResolved()
    {
        base.OnResolved();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="shotGlobalPosition"></param>
    /// <param name="shotGlobalAngle"></param>
    public virtual void Emit(Vector2 shotGlobalPosition, float shotGlobalAngle)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// 自インスタンスをツリーから一時的に取り除く
    /// ※インスタンスは完全には削除されない
    /// </summary>
    public virtual void RemoveSelf()
    {
        // 親ノードを取得してから、子である自ノードを削除する
        GetParent().RemoveChild(this);
        // 弾丸の初期化
        InitializeBullet();
        // 物理処理無効化
        SetPhysicsProcess(false);
        // Removedシグナル出力
        EmitSignal(SignalName.Removed, this);
    }

    /// <summary>
    /// 弾丸初期化
    /// </summary>
    public virtual void InitializeBullet()
    {
        // グローバル座標の初期化
        GlobalPosition = new Vector2(0, 0);
        // 方向を初期化
        Direction = new Vector2(0, 0);
        // 耐久値を回復
        Status.CurrentDur = Status.MaxDur;
        // 経過時間リセット
        ElapsedTime = 0f;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float DamageMultiplier { get; set; } = 1f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float ShipDamageRate { get; set; } = 1f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public Node? Shooter { get; set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public WeaponSource? Source { get; set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public bool IsClone { get; set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IReadOnlyList<StatusPayload> Payload { get; set; } = Array.Empty<StatusPayload>();

    /// <summary>
    /// プールから取得された時のコールバック（IPoolable実装）
    /// </summary>
    public virtual void OnAcquired()
    {
        // 威力倍率を初期化
        DamageMultiplier = 1f;
        ShipDamageRate = 1f;
        // 耐久値を最大値にリセット
        if (Status != null)
        {
            Status.CurrentDur = Status.MaxDur;
        }
        // 表示状態を有効化
        Visible = true;

        // 移動・衝突ストラテジーを毎回新規生成（プール内での状態共有を避けるため）
        MovementStrategy = MovementStrategyResource?.CreateStrategy() ?? new LinearBulletMovement();
        CollisionStrategy = CollisionStrategyResource?.CreateStrategy() ?? new NormalCollisionStrategy();
    }

    /// <summary>
    /// プールに返却される時のコールバック（IPoolable実装）
    /// </summary>
    public virtual void OnReleased()
    {
        // 表示状態を無効化
        Visible = false;
    }
}
