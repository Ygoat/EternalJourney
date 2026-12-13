namespace EternalJourney.Enemy.Base;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.LogicBlocks;
using Chickensoft.Introspection;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.BaseEntity;
using EternalJourney.Common.StatusEffect;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Pooling;
using EternalJourney.Enemy.Base.State;
using EternalJourney.Weapon.Standard;
using Godot;

/// <summary>
/// ベースエネミーインターフェース
/// </summary>
public interface IBaseEnemy : IBaseEntity, IStatusEffectTarget
{
    /// <summary>
    /// ヒットシグナル
    /// </summary>
    public event BaseEnemy.HitEventHandler Hit;

    /// <summary>
    /// 除去シグナル
    /// </summary>
    public event BaseEnemy.RemovedEventHandler Removed;

    /// <summary>
    /// スポーン
    /// </summary>
    /// <param name="shotGlobalPosition"></param>
    /// <param name="shotGlobalAngle"></param>
    public void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle);

    /// <summary>
    /// ダメージを受ける
    /// </summary>
    public void TakeDamage(float damage);

    /// <summary>
    /// ボスか（撃破で次のボスまでの周期が始まる）
    /// </summary>
    public bool IsBoss { get; }

    /// <summary>
    /// 出現時の強化（耐久・速度・使う武器の数）を掛ける
    /// </summary>
    public void ApplyBuff(EnemyBuff buff);
}

/// <summary>
/// ベース弾丸クラス
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BaseEnemy : BaseEntity, IBaseEnemy, IPoolable
{
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>
    /// ベースエネミーロジック
    /// </summary>
    public IBaseEnemyLogic BaseEnemyLogic { get; set; } = default!;

    /// <summary>
    /// ベースエネミーバインド
    /// </summary>
    public LogicBlock.Binding BaseEnemyBinding { get; set; } = default!;

    /// <summary>
    /// ヒットシグナル
    /// </summary>
    [Signal]
    public delegate void HitEventHandler();

    public StatusEffectReceiverManager StatusEffectReceiverManager { get; set; } = new StatusEffectReceiverManager();

    /// <summary>
    /// 自己除去イベント
    /// </summary>
    [Signal]
    public delegate void RemovedEventHandler(BaseEnemy Enemy);

    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    /// <summary>
    /// ボスか
    /// </summary>
    [Export]
    public bool IsBoss { get; set; }

    /// <summary>
    /// 使う武器が複数のとき、横に並べ直すか（ボスのように配置を決めている場合は false）
    /// </summary>
    [Export]
    public bool ArrangeGuns { get; set; } = true;

    /// <summary>
    /// 武器を並べる間隔（px）
    /// </summary>
    [Export]
    public float GunSpacing { get; set; } = 20f;

    /// <summary>
    /// 使っている武器の数
    /// </summary>
    protected int ActiveGunCount { get; private set; } = 1;

    /// <summary>
    /// 強化前の耐久・速度（初回の強化時に覚える）
    /// </summary>
    private float _baseMaxDur = -1f;

    private float _baseSpd;

    /// <summary>
    /// シーンで決めた1番目の武器の位置（並べる基準）
    /// </summary>
    private Vector2? _gunAnchor;

    public override void OnReady()
    {
        base.OnReady();
        AddChild(StatusEffectReceiverManager);
    }

    public override void Setup()
    {
        base.Setup();
        BaseEnemyLogic = new BaseEnemyLogic();
        BaseEnemyBinding = BaseEnemyLogic.Bind();
        BaseEnemyLogic.Set(this as IBaseEnemy);
    }

    public override void OnResolved()
    {
        base.OnResolved();
        // DI解決後に依存を設定
        BaseEnemyLogic.Set(BattleRepo);
        StatusEffectReceiverManager.Get<PoisonEffect>()!.Damaged += OnPoisonDamaged;
        StatusEffectReceiverManager.Get<StunEffect>()!.Stunned += OnStunned;
        StatusEffectReceiverManager.Get<StunEffect>()!.StunEnded += OnStunEnded;
        BaseEnemyBinding
            .OnOutput((in BaseEnemyLogic.Output.ReduceDurability output) =>
            {
                Status.CurrentDur = output.ReducedDurability;
            })
            .OnOutput((in BaseEnemyLogic.Output.StunStart _) => OnStunStart())
            .OnOutput((in BaseEnemyLogic.Output.StunEnd _) => OnStunEnd());
        BaseEnemyLogic.Start<BaseEnemyState.DummyState>();
    }

    /// <summary>
    /// スタン開始時の処理（サブクラスでオーバーライド）
    /// </summary>
    protected virtual void OnStunStart() { }

    /// <summary>
    /// スタン終了時の処理（サブクラスでオーバーライド）
    /// </summary>
    protected virtual void OnStunEnd() { }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="spawnGlobalPosition"></param>
    /// <param name="spawnGlobalAngle"></param>
    /// <exception cref="NotImplementedException"></exception>
    public virtual void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public virtual void RemoveSelf()
    {
        throw new NotImplementedException();
    }

    public void ApplyBuff(EnemyBuff buff)
    {
        if (_baseMaxDur < 0f)
        {
            _baseMaxDur = Status.MaxDur;
            _baseSpd = Status.Spd;
        }
        Status.MaxDur = _baseMaxDur * buff.HpMultiplier;
        Status.CurrentDur = Status.MaxDur;
        Status.Spd = _baseSpd * buff.SpdMultiplier;

        List<Node2D> guns = GetChildren().OfType<IStandardWeapon>().OfType<Node2D>().ToList();
        int count = buff.GunCount == EnemyBuff.ALL_GUNS ? guns.Count : Math.Min(buff.GunCount, guns.Count);
        ActiveGunCount = count;
        if (guns.Count > 0)
        {
            _gunAnchor ??= guns[0].Position;
        }
        for (int i = 0; i < guns.Count; i++)
        {
            bool active = i < count;
            ((IStandardWeapon)guns[i]).SetActive(active);
            guns[i].Visible = active;
            if (active && ArrangeGuns && _gunAnchor is Vector2 anchor)
            {
                // 2門以上は横（機体のローカル Y 方向）に並べる
                guns[i].Position = anchor + new Vector2(0f, (i - (count - 1) / 2f) * GunSpacing);
            }
        }
    }

    /// <summary>
    /// 使っている武器（強化で決めた数だけ）
    /// </summary>
    protected IEnumerable<IStandardWeapon> ActiveGuns() =>
        GetChildren().OfType<IStandardWeapon>().Take(ActiveGunCount);

    public void TakeDamage(float damage) =>
        BaseEnemyLogic.Input(new BaseEnemyLogic.Input.SPDamage(damage));

    private void OnPoisonDamaged(float damage)
    {
        BaseEnemyLogic.Input(new BaseEnemyLogic.Input.PoisonDamage(damage));
    }

    private void OnStunned()
    {
        BaseEnemyLogic.Input(new BaseEnemyLogic.Input.StunStart());
    }

    private void OnStunEnded()
    {
        BaseEnemyLogic.Input(new BaseEnemyLogic.Input.StunEnd());
    }

    /// <summary>
    /// プールから取得された時のコールバック（IPoolable実装）
    /// </summary>
    public virtual void OnAcquired()
    {
        // 耐久値を最大値にリセット
        if (Status != null)
        {
            Status.CurrentDur = Status.MaxDur;
        }
        // 表示状態を有効化
        Visible = true;
        // ロジックのリセット（実装されている場合）
        if (BaseEnemyLogic != null)
        {
            // ステートマシンのリセット処理
        }
    }

    /// <summary>
    /// プールに返却される時のコールバック（IPoolable実装）
    /// </summary>
    public virtual void OnReleased()
    {
        // 表示状態を無効化
        Visible = false;
        // 状態異常をクリア
        if (StatusEffectReceiverManager != null)
        {
            // 状態異常のクリーンアップ処理
        }
    }
}
