namespace EternalJourney.Ship;

using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.LogicBlocks;
using Chickensoft.Collections;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.BaseEntity;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Ship.State;
using Godot;

/// <summary>
/// 宇宙船インターフェース
/// </summary>
public interface IShip : IBaseEntity
{
    /// <summary>
    /// from からいちばん近いターゲットマーカー（敵が狙う部位）
    /// </summary>
    public Marker2D NearestTargetMarker(Vector2 from);

    /// <summary>
    /// 宇宙船の中心マーカー
    /// </summary>
    public IMarker2D CenterMarker { get; set; }

    /// <summary>
    /// 船体の輪郭（敵が重ならないようによける範囲）
    /// </summary>
    public ShipHull Hull { get; }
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

    #region Exports
    /// <summary>
    /// 登場するとき、中央からどれだけ下から入ってくるか（px。画面の外になる距離）
    /// </summary>
    [Export]
    public float EntryDistance { get; set; } = 880f;

    /// <summary>
    /// 登場を始めるまでの時間（秒。ムービーが溶けて消えるのを待つ）
    /// </summary>
    [Export]
    public float EntryDelay { get; set; } = 0.5f;

    /// <summary>
    /// 下から中央に着くまでの時間（秒）
    /// </summary>
    [Export]
    public float EntryDuration { get; set; } = 2.2f;

    /// <summary>
    /// 撃墜されてから、画面の下へ落ちきるまでの時間（秒）
    /// </summary>
    [Export]
    public float SinkDuration { get; set; } = 3f;

    /// <summary>
    /// 落ちていくときの傾き（度）
    /// </summary>
    [Export]
    public float SinkTiltDeg { get; set; } = 24f;

    /// <summary>
    /// 船体の輪郭の、中心から縁までの大きさ（px。左右の推進器まで含む絵の大きさ）
    /// </summary>
    [Export]
    public Vector2 HullHalfSize { get; set; } = new(162f, 188f);

    /// <summary>
    /// 船体の輪郭の、角の丸み（px）
    /// </summary>
    [Export]
    public float HullCornerRadius { get; set; } = 64f;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 船を漂わせる演出（船の位置はこれが決める）
    /// </summary>
    [Node]
    public SpaceDrift SpaceDrift { get; set; } = default!;

    /// <summary>
    /// 敵が狙う8か所のマーカーの親（プレイヤーには見せない）
    /// </summary>
    [Node]
    public Node2D TargetMarkers { get; set; } = default!;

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

    /// <summary>
    /// 船体の絵（船の種類で差し替える）
    /// </summary>
    [Node("Sprite2D")]
    public ISprite2D Sprite { get; set; } = default!;

    /// <summary>
    /// 発光部分の絵
    /// </summary>
    [Node("Sprite2D/PixelGlow")]
    public ISprite2D Glow { get; set; } = default!;

    /// <summary>
    /// 被弾したときに輪郭を光らせるシールド
    /// </summary>
    [Node]
    public ShipShield Shield { get; set; } = default!;

    /// <summary>
    /// 砲台の前に出す盾
    /// </summary>
    [Node]
    public BarricadeWall Barricades { get; set; } = default!;

    /// <summary>
    /// 追加HPがある間、船を縁取る光
    /// </summary>
    [Node]
    public ShellAura Shell { get; set; } = default!;

    /// <summary>
    /// HPが回復したときに湧く、緑の十字の粒
    /// </summary>
    [Node]
    public RepairMotes RepairMotes { get; set; } = default!;

    [Node]
    public Node2D ThrusterLeft { get; set; } = default!;

    [Node]
    public Node2D ThrusterRight { get; set; } = default!;

    [Node]
    public Node2D ThrusterMain { get; set; } = default!;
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

    /// <summary>
    /// 進み具合リポジトリ
    /// </summary>
    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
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

        Status.MaxDur = ShipCatalog.BASE_MAX_HP;
        Status.CurrentDur = ShipCatalog.BASE_MAX_HP;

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
        ShipLogic.Set(ProgressRepo);
        ShipBinding
            .OnOutput((in ShipLogic.Output.HpChanged o) =>
                BattleRepo.NotifyShipHpChanged(o.CurrentHp, o.MaxHp))
            .OnOutput((in ShipLogic.Output.Sink _) => Sink())
            .OnOutput((in ShipLogic.Output.Enter _) => EnterFromBelow())
            .OnOutput((in ShipLogic.Output.SkinChanged o) =>
            {
                Sprite.Texture = GD.Load<Texture2D>(o.SpritePath);
                Glow.Texture = GD.Load<Texture2D>(o.GlowPath);
                Shield.Texture = Sprite.Texture;
                Shell.Texture = Sprite.Texture;
            })
            .OnOutput((in ShipLogic.Output.Repaired o) => RepairMotes.Emit(o.Motes))
            .OnOutput((in ShipLogic.Output.ShieldHit o) => Shield.Strike(o.Position))
            .OnOutput((in ShipLogic.Output.ShieldChanged o) =>
            {
                SetBarrierVisible(o.Form == ShieldForm.Dome);
                Barricades.SetRaised(o.Form == ShieldForm.Barricade);
            })
            .OnOutput((in ShipLogic.Output.ShellChanged o) =>
            {
                Shell.SetAmount(o.Amount);
                SetProcess(o.Amount > 0f);
                BattleRepo.NotifyShipShellChanged(o.Amount);
            });
        // 追加HPがある間だけ、残り時間を数える
        SetProcess(false);

        ShipLogic.Start<ShipState.Alive>();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public Marker2D NearestTargetMarker(Vector2 from)
    {
        // 敵ごとに毎フレーム呼ばれるので、ノードの一覧は一度だけ作る
        _targetMarkers ??= TargetMarkers.GetChildren().OfType<Marker2D>().ToArray();
        return _targetMarkers[TargetPick.NearestIndex(from, _targetMarkers.Select(marker => marker.GlobalPosition).ToArray())];
    }

    private Marker2D[]? _targetMarkers;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public override Vector2 AimPointFrom(Vector2 from) => NearestTargetMarker(from).GlobalPosition;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public ShipHull Hull => new(GlobalPosition, GlobalRotation, HullHalfSize, HullCornerRadius);

    /// <summary>
    /// 画面の下から中央へ、減速しながら入ってくる
    /// </summary>
    private void EnterFromBelow()
    {
        SpaceDrift.Offset = new Vector2(0f, EntryDistance);
        Tween tween = CreateTween();
        tween.TweenInterval(EntryDelay);
        tween.TweenProperty(SpaceDrift, "Offset", Vector2.Zero, EntryDuration).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        // Input の戻り値は Godot の型に変換できないので、値を返さない形で渡す
        tween.TweenCallback(Callable.From(() => { ShipLogic.Input(new ShipLogic.Input.Arrived()); }));
    }

    /// <summary>
    /// 推進器が止まり、傾きながら画面の下へ落ちて、闇に溶けていく
    /// </summary>
    private void Sink()
    {
        // 被弾の処理中に呼ばれるので、当たり判定はフレームの終わりに外す
        SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, 0);
        SetDeferred(CollisionObject2D.PropertyName.CollisionMask, 0);
        ThrusterLeft.Hide();
        ThrusterRight.Hide();
        ThrusterMain.Modulate = new Color(1f, 0.55f, 0.35f, 0.6f);

        Tween tween = CreateTween().SetParallel();
        tween.TweenProperty(SpaceDrift, "Offset", new Vector2(-36f, EntryDistance), SinkDuration)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenProperty(SpaceDrift, "TiltDeg", SinkTiltDeg, SinkDuration).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenProperty(this, "modulate", new Color(0.35f, 0.25f, 0.28f, 0f), SinkDuration * 0.45f).SetDelay(SinkDuration * 0.5f);
        tween.TweenProperty(ThrusterMain, "modulate:a", 0f, SinkDuration * 0.4f);
    }

    public void OnProcess(double delta) => ShipLogic.Input(new ShipLogic.Input.Process((float)delta));

    /// <summary>
    /// 船を包む光の膜（全周の盾）
    /// </summary>
    [Node]
    public Node2D Barrier { get; set; } = default!;

    private Tween? _barrierTween;

    /// <summary>
    /// 光の膜を広げて出し、ゆっくり脈打たせる／縮めて消す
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
