namespace EternalJourney.Enemy.Base;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.LogicBlocks;
using Chickensoft.Introspection;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.BaseEntity;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Pooling;
using EternalJourney.Enemy.Base.State;
using EternalJourney.UiFx;
using EternalJourney.Weapon.Standard;
using Godot;

/// <summary>
/// ベースエネミーインターフェース
/// </summary>
public interface IBaseEnemy : IBaseEntity, IStatusTarget
{
    /// <summary>
    /// 位置（ノードと、状態異常を受ける敵の両方が持つため、ここで1つにまとめる）
    /// </summary>
    public new Vector2 GlobalPosition { get; set; }

    /// <summary>
    /// 状態異常が溜まる先（ボスの部位なら本体。ふつうは自分）
    /// </summary>
    public IStatusTarget StatusHost { get; }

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
    public void TakeDamage(float damage, DamageKind kind, WeaponSource? source = null);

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
    /// 砲を撃ってよい場所にいるか（画面に入りきるまでは撃たない）
    /// </summary>
    public bool InFireZone { get; }

    /// <summary>
    /// 混乱しているか（ほかの敵を攻撃し、船には体当たりなどをしない）
    /// </summary>
    public bool IsConfused { get; }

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

    public bool InFireZone { get; private set; }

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
    public bool IsConfused => _status?.IsConfused == true;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public virtual IStatusTarget StatusHost => this;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public bool Shoots => ActiveGunCount > 0 && GetChildren().OfType<IStandardWeapon>().Any();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public bool IsDefeated => Status.CurrentDur <= 0f;

    /// <summary>
    /// 掛かっている状態異常（出現している間だけ）
    /// </summary>
    private StatusHolder? _status;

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

    public override void OnReady()
    {
        base.OnReady();
        _statusVisual = new EnemyStatusVisual();
        if (GetNodeOrNull<Sprite2D>("%Sprite2D") is Sprite2D body)
        {
            Vector2 size = body.GetRect().Size * body.Scale;
            _statusVisual.BodyRadius = Math.Max(size.X, size.Y) / 2f;
        }
        AddChild(_statusVisual);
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
        BaseEnemyBinding
            .OnOutput((in BaseEnemyLogic.Output.ReduceDurability output) => Status.CurrentDur = output.ReducedDurability)
            .OnOutput((in BaseEnemyLogic.Output.StatusShown output) => ShowStatus(output))
            .OnOutput((in BaseEnemyLogic.Output.Blink _) => Blink());
        BaseEnemyLogic.Start<BaseEnemyState.DummyState>();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    // 画面が埋まるので、デバッグモードでも出さない（調べるときだけ true にする）
    protected override bool ShowsDebug => false;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override string DebugDetail => _status == null ? "" : State.BaseEnemyLogic.DebugTextOf(_status);

    /// <summary>
    /// 状態異常の見た目
    /// </summary>
    private EnemyStatusVisual _statusVisual = default!;

    /// <summary>
    /// 状態異常による機体の色
    /// </summary>
    private Color _statusTint = Colors.White;

    private bool _weaponsConfused;

    private Tween? _blink;

    /// <summary>
    /// 状態異常と、船のスキル「鈍化」による移動速度の倍率（停止中は 0）。移動の計算に掛ける
    /// </summary>
    public float MoveSpeedFactor => (_status?.MoveSpeedScale ?? 1f) * BattleRepo.SlowScaleAt(GlobalPosition);

    /// <summary>
    /// 停止している間の色
    /// </summary>
    [Export]
    public Color StopTint { get; set; } = new(0.6f, 1.15f, 1.7f);

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);
        InFireZone = EnemyFireZone.Contains(InFireZone, GetViewportRect(), GlobalPosition, _statusVisual.BodyRadius);
    }

    /// <summary>
    /// 出現した：状態異常を受けられるようにする（サブクラスの Spawn から呼ぶ）
    /// </summary>
    protected void BeginStatus()
    {
        StatusHolder status = BattleRepo.Status.Register(this, Species);
        _status = status;
        status.LevelChanged += (_, _, _, _) => OnStatusChanged();
        status.ControlStarted += OnStatusChanged;
        status.ControlEnded += OnStatusChanged;
        status.StopStarted += OnStatusChanged;
        status.StopEnded += OnStatusChanged;
        status.DetonationWarning += OnDetonationWarning;
        OnStatusChanged();
    }

    /// <summary>
    /// 戦場を離れた：状態異常をなくす（サブクラスの RemoveSelf から呼ぶ）
    /// </summary>
    protected void EndStatus()
    {
        BattleRepo.Status.Unregister(this);
        _status = null;
        OnStatusChanged();
    }

    private void OnStatusChanged() => BaseEnemyLogic.Input(new BaseEnemyLogic.Input.StatusChanged(_status));

    private void OnDetonationWarning() => BaseEnemyLogic.Input(new BaseEnemyLogic.Input.DetonationWarned());

    /// <summary>
    /// 状態異常を機体の色・アイコン・武器の狙いに反映する
    /// </summary>
    private void ShowStatus(BaseEnemyLogic.Output.StatusShown shown)
    {
        Color tint = shown.Stopped ? StopTint : Colors.White;
        foreach (StatusBadge badge in shown.Badges)
        {
            tint *= EffectColors.TintOf(badge.Element, badge.Level);
        }
        _statusTint = tint;
        _blink?.Kill();
        Modulate = tint;
        _statusVisual.Show(shown.Badges, shown.Confused);
        if (_weaponsConfused != shown.Confused)
        {
            _weaponsConfused = shown.Confused;
            foreach (IStandardWeapon weapon in GetChildren().OfType<IStandardWeapon>())
            {
                weapon.SetConfused(shown.Confused);
            }
        }
    }

    /// <summary>
    /// 点滅の回数と、1回の明滅の長さ（秒）
    /// </summary>
    private const int BLINK_COUNT = 5;

    private const float BLINK_DURATION = 0.16f;

    private void Blink()
    {
        _blink?.Kill();
        _blink = CreateTween().SetLoops(BLINK_COUNT);
        _blink.TweenProperty(this, "modulate", new Color(2.4f, 2.4f, 2.2f), BLINK_DURATION / 2f);
        _blink.TweenCallback(Callable.From(() => Modulate = _statusTint));
        _blink.TweenInterval(BLINK_DURATION / 2f);
    }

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

    public void TakeDamage(float damage, DamageKind kind, WeaponSource? source = null) =>
        BaseEnemyLogic.Input(new BaseEnemyLogic.Input.Damaged(damage, kind, source));

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void TakeStatusDamage(StatusDamage damage) => BaseEnemyLogic.Input(new BaseEnemyLogic.Input.StatusDamaged(damage));

    /// <summary>
    /// プールから取得された時のコールバック（IPoolable実装）
    /// </summary>
    public virtual void OnAcquired()
    {
        InFireZone = false;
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
    }
}
