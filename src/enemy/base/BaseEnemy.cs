namespace EternalJourney.Enemy.Base;

using EternalJourney.Common.Effects;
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
using EternalJourney.Cores.Models.Weapon;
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
    /// 弾以外のダメージを受ける
    /// </summary>
    public void TakeDamage(float damage, DamageKind kind, WeaponType? weapon = null);

    /// <summary>
    /// ボスか（撃破で次のボスまでの周期が始まる）
    /// </summary>
    public bool IsBoss { get; }

    /// <summary>
    /// 雑魚としての種類（ボスとボスの部位は null）
    /// </summary>
    public EnemyKind? Species { get; }

    /// <summary>
    /// 受けるダメージの倍率（守りを固めている・無防備になっているボスで変わる。通常は 1）
    /// </summary>
    public float DamageTakenScale { get; }

    /// <summary>
    /// 船の武器の狙いを引きつけているか（近くの敵より先に狙われる）
    /// </summary>
    public bool DrawsFire { get; }

    /// <summary>
    /// 撃破時の爆発の半径（px。0 なら周囲に被害なし）
    /// </summary>
    public float ExplosionRadius { get; }

    /// <summary>
    /// 撃破時の爆発の、爆心でのダメージ
    /// </summary>
    public float ExplosionDamage { get; }

    /// <summary>
    /// 出現時の強化（耐久・速度・使う武器の数）を掛ける
    /// </summary>
    public void ApplyBuff(EnemyBuff buff);

    /// <summary>
    /// 集団で出るときの隊形（先頭からのずれ・隊の中の番号・隊の人数）を設定する
    /// </summary>
    public void SetFormation(Vector2 offset, int index, int count);

    /// <summary>
    /// ハッキング中か
    /// </summary>
    public bool IsHacked { get; }

    /// <summary>
    /// 止まっているか（スタン中）
    /// </summary>
    public bool IsStunned { get; }

    /// <summary>
    /// 毒を受けているか
    /// </summary>
    public bool IsPoisoned { get; }

    /// <summary>
    /// 隊の中の番号（0 が先頭）
    /// </summary>
    public int GroupIndex { get; }

    /// <summary>
    /// 隊の人数
    /// </summary>
    public int GroupSize { get; }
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

    /// <summary>
    /// 状態異常の受信マネージャー。
    /// 継承シーンはスクリプトを差し替えるため、初期化子で作ると2回作られて1つが解放されずに残る。ツリーに追加する直前に作ること。
    /// </summary>
    public StatusEffectReceiverManager StatusEffectReceiverManager { get; set; } = default!;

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
    /// 雑魚の種類（ボスでは使わない）
    /// </summary>
    [Export]
    public EnemyKind Kind { get; set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public virtual EnemyKind? Species => IsBoss ? null : Kind;

    public float DamageTakenScale { get; protected set; } = 1f;

    public bool DrawsFire { get; protected set; }

    /// <summary>
    /// 撃破時の爆発の半径（px）
    /// </summary>
    [Export]
    public float ExplosionRadius { get; set; } = 70f;

    /// <summary>
    /// 撃破時の爆発の、爆心でのダメージ
    /// </summary>
    [Export]
    public float ExplosionDamage { get; set; } = 6f;

    /// <summary>
    /// 必ず使う武器の数（重装型など、強化に関係なく最初から複数門の敵）
    /// </summary>
    [Export]
    public int MinGunCount { get; set; } = 1;

    /// <summary>
    /// 隊形での先頭からのずれ
    /// </summary>
    public Vector2 FormationOffset { get; private set; }

    /// <summary>
    /// 隊の中の番号（0 が先頭）
    /// </summary>
    public int GroupIndex { get; private set; }

    /// <summary>
    /// 隊の人数
    /// </summary>
    public int GroupSize { get; private set; } = 1;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public bool IsHacked => _hackedTint;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public bool IsStunned => StatusEffectReceiverManager?.Get<StunEffect>()?.IsActive == true;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public bool IsPoisoned => StatusEffectReceiverManager?.Get<PoisonEffect>()?.IsActive == true;

    public void SetFormation(Vector2 offset, int index, int count)
    {
        FormationOffset = offset;
        GroupIndex = index;
        GroupSize = Math.Max(1, count);
    }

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

    /// <summary>
    /// 感電の火花のテクスチャ
    /// </summary>
    private const string SPARK_TEXTURE = "res://assets/pixel/fx/spark.png";

    public override void OnReady()
    {
        base.OnReady();
        StatusEffectReceiverManager ??= new StatusEffectReceiverManager();
        AddChild(StatusEffectReceiverManager);
        // 感電中の火花（状態異常が掛かっている間だけ出す）
        SparkParticles = new CpuParticles2D
        {
            Emitting = false,
            Amount = 10,
            Lifetime = 0.25f,
            Texture = GD.Load<Texture2D>(SPARK_TEXTURE),
            Material = PixelFx.Add,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 22f,
            Spread = 180f,
            Gravity = Vector2.Zero,
            InitialVelocityMin = 20f,
            InitialVelocityMax = 60f,
            ScaleAmountMin = 0.02f,
            ScaleAmountMax = 0.05f,
            Color = new Color(0.6f, 0.85f, 1f),
            LocalCoords = true,
        };
        AddChild(SparkParticles);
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
        StatusEffectReceiverManager.SetDurationScale(() => 1f + BattleRepo.Research.Value.StatusDurationRate);
        PoisonEffect poison = StatusEffectReceiverManager.Get<PoisonEffect>()!;
        poison.Started += UpdateStatusTint;
        poison.Ticked += OnPoisonTicked;
        poison.Ended += UpdateStatusTint;
        StunEffect stun = StatusEffectReceiverManager.Get<StunEffect>()!;
        stun.Started += OnStunned;
        stun.Ended += OnStunEnded;
        HackEffect hack = StatusEffectReceiverManager.Get<HackEffect>()!;
        hack.Started += OnHackStarted;
        hack.Ended += OnHackEnded;
        SparkEffect spark = StatusEffectReceiverManager.Get<SparkEffect>()!;
        spark.Started += OnSparkStarted;
        spark.Ended += OnSparkEnded;
        BaseEnemyBinding
            .OnOutput((in BaseEnemyLogic.Output.ReduceDurability output) =>
            {
                Status.CurrentDur = output.ReducedDurability;
                // 止まっている間は物理処理で耐久を見ないので、尽きたらここで伝える（凍ったまま倒れなくなるのを防ぐ）
                if (output.ReducedDurability <= 0f && IsStunned)
                {
                    OnDepletedWhileStunned();
                }
            })
            .OnOutput((in BaseEnemyLogic.Output.StunStart _) =>
            {
                OnStunStart();
                UpdateStatusTint();
            })
            .OnOutput((in BaseEnemyLogic.Output.StunEnd _) =>
            {
                OnStunEnd();
                UpdateStatusTint();
            })
            .OnOutput((in BaseEnemyLogic.Output.Hacked output) =>
            {
                foreach (IStandardWeapon weapon in GetChildren().OfType<IStandardWeapon>())
                {
                    weapon.SetHacked(output.Active);
                }
                _hackedTint = output.Active;
                UpdateStatusTint();
            })
            .OnOutput((in BaseEnemyLogic.Output.Sparked output) =>
            {
                MoveSpeedFactor = output.MoveSpeedMultiplier;
                foreach (IStandardWeapon weapon in GetChildren().OfType<IStandardWeapon>())
                {
                    weapon.SetFireIntervalScale(output.FireIntervalMultiplier);
                }
                _sparkTint = output.Active;
                SparkParticles.Emitting = output.Active;
                UpdateStatusTint();
            });
        BaseEnemyLogic.Start<BaseEnemyState.DummyState>();
    }

    /// <summary>
    /// 状態異常（感電）による移動速度の倍率。移動の計算に掛ける
    /// </summary>
    public float MoveSpeedFactor { get; private set; } = 1f;

    /// <summary>
    /// ハッキング中の色
    /// </summary>
    [Export]
    public Color HackTint { get; set; } = new(0.55f, 1.5f, 0.65f);

    /// <summary>
    /// 感電中の色
    /// </summary>
    [Export]
    public Color SparkTint { get; set; } = new(0.75f, 0.95f, 1.7f);

    /// <summary>
    /// 毒を受けている間の色
    /// </summary>
    [Export]
    public Color PoisonTint { get; set; } = new(1.05f, 0.7f, 1.4f);

    /// <summary>
    /// 止まっている間の色
    /// </summary>
    [Export]
    public Color StunTint { get; set; } = new(0.6f, 1.15f, 1.7f);

    private bool _hackedTint;

    private bool _sparkTint;

    /// <summary>
    /// 感電中に散る火花
    /// </summary>
    private CpuParticles2D SparkParticles { get; set; } = default!;

    private void OnHackStarted() => BaseEnemyLogic.Input(new BaseEnemyLogic.Input.HackChanged(true));

    private void OnHackEnded() => BaseEnemyLogic.Input(new BaseEnemyLogic.Input.HackChanged(false));

    private void OnSparkStarted() => BaseEnemyLogic.Input(new BaseEnemyLogic.Input.SparkChanged(true));

    private void OnSparkEnded() => BaseEnemyLogic.Input(new BaseEnemyLogic.Input.SparkChanged(false));

    /// <summary>
    /// 状態異常に応じて機体の色を変える（重なっていれば掛け合わせる）
    /// </summary>
    private void UpdateStatusTint()
    {
        Color tint = Colors.White;
        if (_hackedTint)
        {
            tint *= HackTint;
        }
        if (_sparkTint)
        {
            tint *= SparkTint;
        }
        if (IsPoisoned)
        {
            tint *= PoisonTint;
        }
        if (IsStunned)
        {
            tint *= StunTint;
        }
        Modulate = tint;
    }

    /// <summary>
    /// スタン中に耐久が尽きたときの処理（サブクラスでオーバーライド）
    /// </summary>
    protected virtual void OnDepletedWhileStunned() { }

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

    public virtual void ApplyBuff(EnemyBuff buff)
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
        int count = buff.GunCount == EnemyBuff.ALL_GUNS ? guns.Count : Math.Min(Math.Max(buff.GunCount, MinGunCount), guns.Count);
        if (buff.LeaderOnly && GroupIndex > 0)
        {
            count = 0;
        }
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

    public void TakeDamage(float damage, DamageKind kind, WeaponType? weapon = null) =>
        BaseEnemyLogic.Input(new BaseEnemyLogic.Input.Damaged(damage, kind, weapon));

    private void OnPoisonTicked() => BaseEnemyLogic.Input(new BaseEnemyLogic.Input.PoisonTicked());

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
