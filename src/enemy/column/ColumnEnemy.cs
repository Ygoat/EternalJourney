namespace EternalJourney.Enemy.Column;

using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.Collections;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Bullet.Base;
using EternalJourney.Cores.Consts;
using EternalJourney.Enemy.Base;
using EternalJourney.Enemy.Column.State;
using EternalJourney.Ship;
using EternalJourney.Weapon.Standard;
using Godot;

/// <summary>
/// 隊列型エネミーインターフェース
/// </summary>
public interface IColumnEnemy : IBaseEnemy
{
    int ScoreValue { get; }

    /// <summary>
    /// 旋回の半径まで近づく速さ（px/秒）
    /// </summary>
    float ApproachSpeed { get; }

    /// <summary>
    /// 旋回の半径（px）
    /// </summary>
    float OrbitRadius { get; }

    /// <summary>
    /// 旋回の角速度（度/秒）
    /// </summary>
    float OrbitAngularSpeed { get; }

    /// <summary>
    /// 時計回りか
    /// </summary>
    bool Clockwise { get; }

    /// <summary>
    /// 前の機体から遅れて続く時間（秒）
    /// </summary>
    float FollowDelay { get; }

    /// <summary>
    /// 旋回する時間（秒）
    /// </summary>
    float CircleDuration { get; }

    /// <summary>
    /// 横一列に並ぶときの船からの距離（px）
    /// </summary>
    float LineRadius { get; }

    /// <summary>
    /// 横一列に並ぶときの間隔（px）
    /// </summary>
    float LineSpacing { get; }

    /// <summary>
    /// 並ぶのにかける時間（秒）
    /// </summary>
    float AlignDuration { get; }

    /// <summary>
    /// チャージの時間（秒）
    /// </summary>
    float ChargeDuration { get; }

    /// <summary>
    /// ビームの照射時間（秒）
    /// </summary>
    float BeamDuration { get; }

    /// <summary>
    /// ビームの攻撃力（1秒あたり）
    /// </summary>
    float BeamAtk { get; }
}

/// <summary>
/// 隊列型エネミー（表示とロジックの橋渡し）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class ColumnEnemy : BaseEnemy, IColumnEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IColumnEnemyLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;

    private const float BODY_ROTATION_SPEED = 0.15f;

    private float _faceAngle;

    private bool _beaming;

    private Tween? _hitFlash;
    #endregion State

    #region Exports
    [Export]
    public int ScoreValue { get; set; } = 40;

    [Export]
    public float ApproachSpeed { get; set; } = 220f;

    [Export]
    public float OrbitRadius { get; set; } = 300f;

    [Export]
    public float OrbitAngularSpeed { get; set; } = 45f;

    [Export]
    public bool Clockwise { get; set; } = true;

    [Export]
    public float FollowDelay { get; set; } = 0.45f;

    [Export]
    public float CircleDuration { get; set; } = 6f;

    [Export]
    public float LineRadius { get; set; } = 330f;

    [Export]
    public float LineSpacing { get; set; } = 70f;

    [Export]
    public float AlignDuration { get; set; } = 1.4f;

    [Export]
    public float ChargeDuration { get; set; } = 1.5f;

    [Export]
    public float BeamDuration { get; set; } = 1.8f;

    [Export]
    public float BeamAtk { get; set; } = 16f;

    /// <summary>
    /// ビームの色
    /// </summary>
    [Export]
    public Color BeamColor { get; set; } = new(1f, 0.3f, 0.8f, 0.9f);
    #endregion Exports

    #region Nodes
    [Node]
    public IVisibleOnScreenNotifier2D VisibleOnScreenNotifier2D { get; set; } = default!;

    [Node]
    public ISprite2D Sprite2D { get; set; } = default!;

    [Node("%EnemyDamageVisual")]
    public EnemyDamageVisual DamageVisual { get; set; } = default!;

    /// <summary>
    /// ビーム
    /// </summary>
    [Node]
    public Line2D BeamLine { get; set; } = default!;

    /// <summary>
    /// チャージの予告線
    /// </summary>
    [Node]
    public Line2D AimLine { get; set; } = default!;

    /// <summary>
    /// チャージの光
    /// </summary>
    [Node]
    public Sprite2D ChargeGlow { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public EntityTable<int> EntityTable => this.DependOn<EntityTable<int>>();
    #endregion Dependencies

    public override void Setup()
    {
        base.Setup();
        Logic = new ColumnEnemyLogic();
        Logic.Set(this as IColumnEnemy);
        Binding = Logic.Bind();
        CollisionLayer = CollisionEntity.Enemy;
        CollisionMask = CollisionEntity.Ship | CollisionEntity.PlayerBullet;
        TopLevel = true;
    }

    public override void OnResolved()
    {
        base.OnResolved();
        Logic.Set(BattleRepo);
        Logic.Set(EntityTable.Get<IShip>(0)!);

        foreach (IStandardWeapon weapon in GetChildren().OfType<IStandardWeapon>())
        {
            weapon.SetTargetMask(CollisionEntity.Ship);
            weapon.SetPlayerOwned(false);
        }

        Binding
            .OnOutput((in ColumnEnemyLogic.Output.StartInvade output) =>
            {
                GlobalPosition = output.SpawnGlobalPosition;
                GlobalRotation = output.Angle;
                _faceAngle = output.Angle;
                SetPhysicsProcess(true);
            })
            .OnOutput((in ColumnEnemyLogic.Output.CurrentDurChange output) =>
            {
                if (output.CurrentDur < Status.CurrentDur)
                {
                    HitFlash();
                }
                Status.CurrentDur = output.CurrentDur;
            })
            .OnOutput((in ColumnEnemyLogic.Output.Move output) => GlobalPosition += output.PositionDelta)
            .OnOutput((in ColumnEnemyLogic.Output.Face output) => _faceAngle = output.Angle)
            .OnOutput((in ColumnEnemyLogic.Output.DamageStageChanged output) => DamageVisual.SetStage(output.Stage))
            .OnOutput((in ColumnEnemyLogic.Output.WeaponEnabled output) =>
            {
                foreach (IStandardWeapon weapon in ActiveGuns())
                {
                    weapon.SetActive(output.Enabled);
                }
            })
            .OnOutput((in ColumnEnemyLogic.Output.Charge output) => ShowCharge(output.Ratio))
            .OnOutput((in ColumnEnemyLogic.Output.Beam output) =>
            {
                _beaming = output.Active;
                BeamLine.Visible = output.Active;
            })
            .OnOutput((in ColumnEnemyLogic.Output.Destroyed _) => CallDeferred(nameof(RemoveSelf)));

        AreaEntered += OnAreaEntered;
        BeamLine.DefaultColor = BeamColor;
        AimLine.DefaultColor = new Color(BeamColor, 0.35f);
        Logic.Start<ColumnEnemyState.SpawnWait>();
    }

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);
        GlobalRotation = Mathf.LerpAngle(GlobalRotation, _faceAngle, BODY_ROTATION_SPEED);
        // 感電中は動き全体を遅くする
        Logic.Input(new ColumnEnemyLogic.Input.PhysicsProcess((float)delta * MoveSpeedFactor));
        UpdateBeamEnds();
    }

    /// <summary>
    /// ビームで狙っている部位（撃っていない間は null）
    /// </summary>
    private Marker2D? _beamTarget;

    /// <summary>
    /// ビーム・予告線を狙っている部位まで伸ばし、太さを脈打たせる
    /// </summary>
    private void UpdateBeamEnds()
    {
        if (!BeamLine.Visible && !AimLine.Visible)
        {
            _beamTarget = null;
            return;
        }
        IShip? ship = EntityTable.Get<IShip>(0);
        if (ship == null)
        {
            return;
        }
        // 狙いを付けてから撃ち終えるまで、同じ部位を狙い続ける
        _beamTarget ??= ship.NearestTargetMarker(GlobalPosition);
        Vector2 end = ToLocal(ship.Hull.EntryPoint(GlobalPosition, _beamTarget.GlobalPosition));
        Vector2 start = new(22f, 0f);
        BeamLine.Points = new[] { start, end };
        AimLine.Points = new[] { start, end };
        if (_beaming)
        {
            BeamLine.Width = 14f + 5f * Mathf.Sin(Time.GetTicksMsec() * 0.04f);
        }
    }

    /// <summary>
    /// チャージの光を溜まり具合に合わせて大きくし、予告線を出す
    /// </summary>
    private void ShowCharge(float ratio)
    {
        bool charging = ratio > 0f;
        ChargeGlow.Visible = charging;
        AimLine.Visible = charging;
        if (charging)
        {
            ChargeGlow.Scale = Vector2.One * (0.04f + 0.14f * ratio);
            AimLine.Width = 1f + 3f * ratio;
        }
    }

    private void HitFlash()
    {
        _hitFlash?.Kill();
        _hitFlash = CreateTween();
        _hitFlash.TweenMethod(Callable.From<float>(v => Sprite2D.SelfModulate = new Color(1f + 2f * v, 1f + 2f * v, 1f + 2f * v)), 1f, 0f, 0.1f);
    }

    public override void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle) =>
        Logic.Input(new ColumnEnemyLogic.Input.Spawn(spawnGlobalPosition));

    protected override void OnStunStart() => SetPhysicsProcess(false);

    protected override void OnStunEnd() => SetPhysicsProcess(true);

    protected override void OnDepletedWhileStunned() => Logic.Input(new ColumnEnemyLogic.Input.Depleted());

    private void OnAreaEntered(Area2D area)
    {
        // 自分の撃った弾（ハッキング中）には当たらない
        if (area is IBaseBullet baseBullet && baseBullet.Shooter != this)
        {
            Logic.Input(new ColumnEnemyLogic.Input.BulletHit(baseBullet));
        }
    }

    public override void RemoveSelf()
    {
        GetParent().RemoveChild(this);
        GlobalPosition = Vector2.Zero;
        Status.CurrentDur = Status.MaxDur;
        StatusEffectReceiverManager.RemoveAll();
        BeamLine.Visible = false;
        AimLine.Visible = false;
        ChargeGlow.Visible = false;
        SetPhysicsProcess(false);
        EmitSignal(BaseEnemy.SignalName.Removed, this);
    }

    // 注意: プールに返却するたびにツリーから外れるため、OnExitTree では Logic / Binding を Dispose しない。
}
