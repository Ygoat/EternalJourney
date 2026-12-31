namespace EternalJourney.Pickup;

using Chickensoft.AutoInject;
using Chickensoft.Collections;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Pooling;
using EternalJourney.MagnetPulse;
using EternalJourney.Pickup.State;
using EternalJourney.Ship;
using Godot;

/// <summary>
/// 回収物インターフェース
/// </summary>
public interface IPickup : IArea2D
{
    /// <summary>
    /// 種類
    /// </summary>
    PickupKind Kind { get; }

    /// <summary>
    /// 落下速度（px/秒）
    /// </summary>
    float FallSpeed { get; }

    /// <summary>
    /// 吸引開始時の速度（px/秒）
    /// </summary>
    float AttractSpeed { get; }

    /// <summary>
    /// 吸引中の加速度（px/秒²）
    /// </summary>
    float AttractAcceleration { get; }

    /// <summary>
    /// これより下に流れたら消えるY座標
    /// </summary>
    float DespawnY { get; }

    /// <summary>
    /// 指定位置にドロップする
    /// </summary>
    /// <param name="globalPosition">敵を倒した位置</param>
    /// <param name="piece">中身の量と見た目</param>
    /// <param name="scatter">散らばる向きと強さ（各軸 -1〜1）</param>
    void Drop(Vector2 globalPosition, LootPiece piece, Vector2 scatter);
}

/// <summary>
/// 回収物クラス（敵が落とすスクラップ・エナジーコア・リペアコア。散らばったあと下に流れ、磁気パルスで船に集まる）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Pickup : Area2D, IPickup, IPoolable
{
    public override void _Notification(int what) => this.Notify(what);

    #region Signals
    /// <summary>
    /// 除去シグナル（プールへの返却通知）
    /// </summary>
    [Signal]
    public delegate void RemovedEventHandler(Pickup pickup);
    #endregion Signals

    #region State
    /// <summary>
    /// 回収物ロジック
    /// </summary>
    public IPickupLogic PickupLogic { get; set; } = default!;

    /// <summary>
    /// 回収物ロジックバインド
    /// </summary>
    public LogicBlock.Binding PickupBinding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 種類
    /// </summary>
    [Export]
    public PickupKind Kind { get; set; }

    /// <summary>
    /// 大きさごとの絵（小・中・大の順）
    /// </summary>
    [Export]
    public Texture2D[] Textures { get; set; } = System.Array.Empty<Texture2D>();

    /// <summary>
    /// 大きさごとの発光部分の絵（小・中・大の順。光らないものは空）
    /// </summary>
    [Export]
    public Texture2D[] GlowTextures { get; set; } = System.Array.Empty<Texture2D>();

    /// <summary>
    /// 飛び散る光の色
    /// </summary>
    [Export]
    public Color SparkColor { get; set; } = new(1f, 0.85f, 0.35f);

    /// <summary>
    /// 落下速度（px/秒）
    /// </summary>
    [Export]
    public float FallSpeed { get; set; } = 360f;

    /// <summary>
    /// 吸引開始時の速度（px/秒）
    /// </summary>
    [Export]
    public float AttractSpeed { get; set; } = 300f;

    /// <summary>
    /// 吸引中の加速度（px/秒²）
    /// </summary>
    [Export]
    public float AttractAcceleration { get; set; } = 900f;

    /// <summary>
    /// これより下に流れたら消えるY座標
    /// </summary>
    [Export]
    public float DespawnY { get; set; } = 1400f;
    #endregion Exports

    #region Nodes
    [Node]
    public Sprite2D Body { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 船（船体の輪郭と、吸い寄せる先に使う）
    /// </summary>
    private IShip Ship => EntityTable.Get<IShip>(0)!;

    /// <summary>
    /// 発光部分の絵（ないものもある）
    /// </summary>
    private Sprite2D? Glow => GetNodeOrNull<Sprite2D>("Body/PixelGlow");

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    [Dependency]
    public EntityTable<int> EntityTable => this.DependOn<EntityTable<int>>();
    #endregion Dependencies

    public void Setup()
    {
        PickupLogic = new PickupLogic();
        PickupBinding = PickupLogic.Bind();

        // 回収物の層に置き、Shipと磁気パルスだけを検知する
        CollisionLayer = CollisionEntity.Pickup;
        CollisionMask = CollisionEntity.Ship | CollisionEntity.MagnetPulse;
        // 親ノードの座標に影響されないようにする
        TopLevel = true;
    }

    public void OnResolved()
    {
        PickupLogic.Set(this as IPickup);
        PickupLogic.Set(BattleRepo);
        PickupLogic.Set(Ship);

        PickupBinding
            .OnOutput((in PickupLogic.Output.Appeared output) =>
            {
                GlobalPosition = output.GlobalPosition;
                SetTail(Vector2.Zero);
                Body.Texture = Textures[(int)output.Size];
                if (Glow is Sprite2D glow)
                {
                    glow.Texture = GlowTextures[(int)output.Size];
                }
                if (output.Bounced)
                {
                    LaunchEffect(output.GlobalPosition);
                }
                SetPhysicsProcess(true);
            })
            .OnOutput((in PickupLogic.Output.Move output) =>
            {
                GlobalPosition += output.PositionDelta;
            })
            .OnOutput((in PickupLogic.Output.Pulled output) => SetTail(output.Velocity * TAIL_TIME))
            .OnOutput((in PickupLogic.Output.Collected _) =>
            {
                // 回収のきらめき
                SparkBurst.Spawn(GetViewport(), GlobalPosition, SparkColor,
                    count: 7, speed: 150f, lifetime: 0.3f, width: 1.8f, flashRadius: 10f);
            })
            .OnOutput((in PickupLogic.Output.RemoveSelf _) =>
            {
                // 物理クエリのフラッシュ中にツリーを変更できないため遅延させる
                CallDeferred(nameof(RemoveSelf));
            });

        AreaEntered += OnAreaEntered;
        PickupLogic.Start<PickupState.Idle>();
    }

    public void OnPhysicsProcess(double delta)
    {
        PickupLogic.Input(new PickupLogic.Input.PhysicsProcess(delta));
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void Drop(Vector2 globalPosition, LootPiece piece, Vector2 scatter)
    {
        PickupLogic.Input(new PickupLogic.Input.Drop(globalPosition, piece, scatter, GetViewportRect(), Ship.Hull));
    }

    /// <summary>
    /// 磁気パルスに引かれている間の光の尾（磁気パルスの波と同じ色）
    /// </summary>
    public override void _Draw()
    {
        if (_tail == Vector2.Zero)
        {
            return;
        }
        const int DOTS = 9;
        for (int i = DOTS; i > 0; i--)
        {
            float back = (float)i / DOTS;
            PixelFx.DrawDot(this, -_tail * back, Mathf.RoundToInt(Mathf.Lerp(7f, 1f, back)), new Color(_pullColor, 0.9f * (1f - (back * 0.8f))));
        }
    }

    private void SetTail(Vector2 tail)
    {
        if (tail != _tail)
        {
            _tail = tail;
            QueueRedraw();
        }
    }

    /// <summary>
    /// 尾の長さ（引かれる速さの何秒分か）と色
    /// </summary>
    private const float TAIL_TIME = 0.09f;

    private static readonly Color _pullColor = new(0.35f, 0.9f, 1f);

    /// <summary>
    /// 光の尾（引かれる向きと長さ。引かれていなければ 0）
    /// </summary>
    private Vector2 _tail;

    /// <summary>
    /// 上へ跳ね飛ぶときの、飛び出す光と回転
    /// </summary>
    private void LaunchEffect(Vector2 globalPosition)
    {
        SparkBurst.Spawn(GetViewport(), globalPosition, SparkColor,
            count: 9, speed: 260f, lifetime: 0.35f, direction: Vector2.Down, spreadDeg: 50f, width: 2f, flashRadius: 14f);
        Tween spin = CreateTween();
        spin.TweenProperty(Body, "rotation", Mathf.Tau * 2f, 0.85f).From(0f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
    }

    /// <summary>
    /// プールから取得された時のコールバック
    /// </summary>
    public void OnAcquired()
    {
    }

    /// <summary>
    /// プールに返却された時のコールバック
    /// </summary>
    public void OnReleased()
    {
        SetPhysicsProcess(false);
    }

    /// <summary>
    /// 自インスタンスをツリーから一時的に取り除く（プールへ返却される）
    /// </summary>
    public void RemoveSelf()
    {
        GetParent().RemoveChild(this);
        SetPhysicsProcess(false);
        EmitSignal(SignalName.Removed, this);
    }

    // 注意: プールに返却するたびにツリーから外れるため、OnExitTree では Logic / Binding を Dispose しない。
    // 破棄はファクトリがプールごと解放する際に行われる。

    private void OnAreaEntered(Area2D area)
    {
        if (area is IMagnetPulse)
        {
            PickupLogic.Input(new PickupLogic.Input.PulseTouched());
        }
        else if (area is IShip)
        {
            PickupLogic.Input(new PickupLogic.Input.ShipTouched());
        }
    }
}
