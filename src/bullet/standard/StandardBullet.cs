namespace EternalJourney.Bullet.Standard;

using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Bullet.Base;
using EternalJourney.Bullet.Standard.State;
using EternalJourney.Bullet.Strategies.Movement;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using Godot;

// TODO: TopLevelの設定をエディター画面上で設定しているため、コード上で設定するようにする。
// 現状コード側で設定するとエラーとなる

/// <summary>
/// スタンダード弾丸インターフェース
/// </summary>
public interface IStandardBullet : IBaseBullet
{
}

/// <summary>
/// 弾丸クラス（通常弾・貫通弾など。爆発する弾は BlastBullet）。
/// 一度にたくさん出るので、ノードは必要なものだけにする（尾は速い弾だけが、使うときに作る）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class StandardBullet : BaseBullet, IStandardBullet
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    /// <summary>
    /// 弾丸ロジック
    /// </summary>
    public BulletLogic BulletLogic { get; set; } = default!;

    /// <summary>
    /// 弾丸ロジックバインド
    /// </summary>
    public LogicBlock.Binding BulletBinding { get; set; } = default!;

    [Dependency] public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    #endregion State

    #region Exports
    /// <summary>
    /// 味方が撃ったときの弾の画像（未設定ならシーンの画像のまま）
    /// </summary>
    [Export]
    public Texture2D? PlayerTexture { get; set; }

    /// <summary>
    /// 敵が撃ったときの弾の画像（未設定ならシーンの画像のまま）
    /// </summary>
    [Export]
    public Texture2D? EnemyTexture { get; set; }

    /// <summary>
    /// 味方の弾の光（周りのぼかし）の色
    /// </summary>
    [Export]
    public Color PlayerGlowColor { get; set; } = new(0.3f, 0.7f, 1f, 0.5f);

    /// <summary>
    /// 敵の弾の光（周りのぼかし）の色
    /// </summary>
    [Export]
    public Color EnemyGlowColor { get; set; } = new(1f, 0.3f, 0.25f, 0.55f);

    /// <summary>
    /// 1フレームの移動がこの距離（px）を超えたら弾道の尾を出す
    /// </summary>
    [Export]
    public float TrailThreshold { get; set; } = 9f;

    /// <summary>
    /// 弾道の尾の長さ（1フレームの移動距離に対する倍率）
    /// </summary>
    [Export]
    public float TrailLengthRatio { get; set; } = 1.6f;

    /// <summary>
    /// 弾道の尾の最大の長さ（px）
    /// </summary>
    [Export]
    public float TrailMaxLength { get; set; } = 160f;

    /// <summary>
    /// 弾の絵を回す速さ（度/秒。ブーメランや機雷）
    /// </summary>
    [Export]
    public float SpinSpeed { get; set; }

    /// <summary>
    /// 稲妻の色
    /// </summary>
    [Export]
    public Color ChainColor { get; set; } = new(0.55f, 0.85f, 1f);
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 画面外検知用通知ノード
    /// </summary>
    [Node]
    public IVisibleOnScreenNotifier2D VisibleOnScreenNotifier2D { get; set; } = default!;

    /// <summary>
    /// 弾丸コリジョンシェイプ
    /// </summary>
    [Node]
    public ICollisionShape2D BulletCollisionShape2D { get; set; } = default!;

    /// <summary>
    /// 弾丸画像
    /// </summary>
    [Node]
    public ISprite2D BulletSprite2D { get; set; } = default!;

    /// <summary>
    /// 弾の周りの光（演出）
    /// </summary>
    [Node]
    public Sprite2D Glow { get; set; } = default!;

    #endregion Nodes

    /// <summary>
    /// 高速な弾の弾道の尾（速くなったときに作る）
    /// </summary>
    private Line2D? _trail;

    /// <summary>
    /// 高速時のすり抜け対策（移動距離ぶん当たり判定を伸ばす）
    /// </summary>
    private SweptCollision? _swept;

    /// <summary>
    /// 今回の飛翔の速さ（px/フレーム。弾速アップを掛けた後の値）
    /// </summary>
    private float _flightSpd;

    /// <summary>
    /// 分身の弾を生む要求（ファクトリが受ける）
    /// </summary>
    public event System.Action<StandardBullet, BulletLogic.Output.Clone>? CloneRequested;

    /// <summary>
    /// 撃ったときの威力の倍率と大きさ（「成長弾」の基準）
    /// </summary>
    private float _launchDamage = 1f;

    private Vector2 _launchScale = Vector2.One;

    /// <summary>
    /// 今回撃った場所
    /// </summary>
    private Vector2 _origin;

    /// <summary>
    /// 狙っている敵（追尾する弾だけ）
    /// </summary>
    private Area2D? _target;

    /// <summary>
    /// 次に狙う敵を探し直すまでのフレーム数
    /// </summary>
    private int _searchWait;

    /// <summary>
    /// 狙う敵を探し直す間隔（フレーム）
    /// </summary>
    private const int SEARCH_INTERVAL = 6;

    /// <summary>
    /// 狙う敵を探す距離（px）
    /// </summary>
    private const float SEARCH_RANGE = 520f;

    public override void Setup()
    {
        base.Setup();

        BulletLogic = new BulletLogic();
        BulletBinding = BulletLogic.Bind();
        BulletLogic.Set(this as IBaseBullet);
        // コリジョンレイヤーは陣営ごとに異なるため、弾丸ファクトリーが射出時に設定する
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public override void OnResolved()
    {
        base.OnResolved();

        // DI解決後に依存を設定
        BulletLogic.Set(BattleRepo);

        // [Node] の ICollisionShape2D はアダプターなので、形を差し替えるために実体のノードを取る
        if (GetNodeOrNull<CollisionShape2D>("%BulletCollisionShape2D") is CollisionShape2D collisionShape)
        {
            _swept = new SweptCollision(collisionShape);
        }

        BulletBinding
            .OnState<BulletState.InFlight>(state =>
            {
                // 射出時の位置を設定(武器の発射口の位置)
                GlobalPosition = state.ShotGlobalPosition;
                _origin = state.ShotGlobalPosition;
                _target = null;
                _searchWait = 0;
                // 射出時の方向を設定(武器の向いている方向)
                Direction = new Vector2(1, 0).Rotated(state.ShotGlobalAngle);
                // 弾丸の向きを設定（武器の向いている方向）
                Rotation = state.ShotGlobalAngle;
                // 撃った直後は伸ばさない（銃口から後ろへ判定が伸びないように）
                _swept?.Update(0f);
                HideTrail();

                // 弾丸テクスチャ表示と弾丸当たり判定有効化
                CallDeferred(nameof(SetBulletBodyEnabled), true);

                SetPhysicsProcess(true);
            })
            .OnOutput((in BulletLogic.Output.Move output) =>
            {
                GlobalPosition += output.NextPositionDelta;
                Direction = output.Direction;
                Rotation = output.Direction.Angle();
                UpdateSweep(output.NextPositionDelta.Length());
            })
            .OnOutput((in BulletLogic.Output.CurrentDurChange output) =>
            {
                Status.CurrentDur = output.CurrentDur;
            })
            .OnOutput((in BulletLogic.Output.SpdUpdated output) =>
            {
                // Status.Spd に書き戻すと、弾を使い回すたびに倍率が重なって速くなり続ける
                _flightSpd = output.Spd;
            })
            .OnOutput((in BulletLogic.Output.Chain output) => QueueChain(output))
            .OnOutput((in BulletLogic.Output.Ricochet output) => QueueRicochet(output))
            .OnOutput((in BulletLogic.Output.Grown output) =>
            {
                DamageMultiplier = _launchDamage * output.Damage;
                Scale = _launchScale * output.Size;
            })
            .OnOutput((in BulletLogic.Output.Clone output) => CloneRequested?.Invoke(this, output))
            .OnOutput((in BulletLogic.Output.Collapse _) =>
            {
                SetPhysicsProcess(false);
                HideTrail();
            })
            // フレーム終わりにRemoveSelf()呼び出し
            .OnOutput((in BulletLogic.Output.RemoveSelf _) => CallDeferred(nameof(RemoveSelf)));

        // コリジョンイベント設定
        AreaEntered += OnAreaEntered;
        // 画面外イベント
        VisibleOnScreenNotifier2D.ScreenExited += OnScreenExited;
        // ロジック初期化
        BulletLogic.Start<BulletState.EmitWait>();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="delta"></param>
    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);

        // 経過時間を更新
        ElapsedTime += (float)delta;
        // PhysicsProcess入力（移動ストラテジーを渡す）
        BulletLogic.Input(new BulletLogic.Input.PhysicsProcess(
            new BulletMotion(GlobalPosition, Direction, _flightSpd, ElapsedTime, (float)delta, _origin, FindTarget()),
            MovementStrategy,
            GetViewportRect()));
        if (SpinSpeed != 0f)
        {
            BulletSprite2D.RotationDegrees += SpinSpeed * (float)delta;
        }
    }

    /// <summary>
    /// 狙う敵の位置（追尾しない弾は null）。画面に入っている近い敵を狙い、倒れるか画面を出たら選び直す。
    /// 敵の撃った弾は船を狙う
    /// </summary>
    private Vector2? FindTarget()
    {
        if (!MovementStrategy.NeedsTarget)
        {
            return null;
        }
        if (!IsPlayerOwned)
        {
            return CollisionLayer == CollisionEntity.EnemyBullet ? BattleRepo.ShipPosition : null;
        }
        Rect2 screen = GetViewportRect();
        // 倒れた敵はプールへ戻ってツリーから外れる
        bool alive = _target != null && IsInstanceValid(_target) && _target.IsInsideTree() && screen.HasPoint(_target.GlobalPosition);
        if (!alive)
        {
            _target = null;
            if (--_searchWait <= 0)
            {
                _searchWait = SEARCH_INTERVAL;
                Area2D[] near = EnemyQuery.Near(GetWorld2D(), GlobalPosition, SEARCH_RANGE, TARGET_CANDIDATES)
                    .Where(area => screen.HasPoint(area.GlobalPosition)).Take(TARGET_SPREAD).ToArray();
                // 同時に撃った弾が同じ敵へ固まらないよう、弾ごとに狙いを散らす
                _target = near.Length > 0 ? near[GetInstanceId() % (ulong)near.Length] : null;
            }
        }
        return _target?.GlobalPosition;
    }

    /// <summary>
    /// 狙う敵を選ぶときに調べる数
    /// </summary>
    private const int TARGET_CANDIDATES = 8;

    /// <summary>
    /// 近い順に何体までへ狙いを散らすか
    /// </summary>
    private const int TARGET_SPREAD = 3;

    /// <summary>
    /// 稲妻の太さ（px）
    /// </summary>
    private const float CHAIN_THICKNESS = 5f;

    /// <summary>
    /// 稲妻が消えるまでの時間（秒）
    /// </summary>
    private const float CHAIN_DURATION = 0.16f;

    /// <summary>
    /// 稲妻は、当たり判定の通知が終わってから近くの敵を探す（通知の最中は物理クエリを使えない）
    /// </summary>
    private void QueueChain(BulletLogic.Output.Chain chain)
    {
        var from = (Area2D)chain.From;
        Vector2 origin = from.GlobalPosition;
        Node parent = GetParent();
        World2D world = GetWorld2D();
        Callable.From(() =>
        {
            if (!IsInstanceValid(parent) || !parent.IsInsideTree())
            {
                return;
            }
            foreach (Area2D area in EnemyQuery.Near(world, origin, chain.Range, chain.Count, new[] { from }))
            {
                Vector2 to = area.GlobalPosition;
                ((IBaseEnemy)area).TakeDamage(chain.Damage, DamageKind.Bullet, chain.Weapon);
                LightningArc.Draw(parent, origin, to, ChainColor, CHAIN_THICKNESS, CHAIN_DURATION);
            }
        }).CallDeferred();
    }

    /// <summary>
    /// 当たった敵の次に近い敵へ向きを変える
    /// </summary>
    private void QueueRicochet(BulletLogic.Output.Ricochet ricochet)
    {
        var from = (Area2D)ricochet.From;
        Callable.From(() =>
        {
            if (!IsInsideTree())
            {
                return;
            }
            if (EnemyQuery.Near(GetWorld2D(), GlobalPosition, ricochet.Range, 1, new[] { from }) is [Area2D next, ..])
            {
                Direction = GlobalPosition.DirectionTo(next.GlobalPosition);
                Rotation = Direction.Angle();
            }
        }).CallDeferred();
    }

    /// <summary>
    /// 射出
    /// </summary>
    /// <param name="shotGlobalPosition"></param>
    /// <param name="shotGlobalAngle"></param>
    public override void Emit(Vector2 shotGlobalPosition, float shotGlobalAngle)
    {
        _launchDamage = DamageMultiplier;
        _launchScale = Scale;
        // 当たる相手で弾の見た目を変える（敵に当たる弾は青、船に当たる弾は赤。混乱した敵の弾は青になる）
        bool friendly = CollisionLayer == CollisionEntity.PlayerBullet;
        Texture2D? texture = friendly ? PlayerTexture : EnemyTexture;
        if (texture != null)
        {
            BulletSprite2D.Texture = texture;
        }
        _shotColor = friendly ? PlayerGlowColor : EnemyGlowColor;
        Glow.Modulate = _shotColor;
        BulletLogic.Input(new BulletLogic.Input.Emit(shotGlobalPosition, shotGlobalAngle));
    }

    /// <summary>
    /// 1フレームで進んだ距離に合わせて当たり判定を伸ばし、速いときは弾道の尾を出す
    /// </summary>
    private void UpdateSweep(float step)
    {
        float scale = Mathf.Max(0.01f, Scale.X);
        _swept?.Update(step / scale);
        bool fast = step > TrailThreshold;
        if (!fast)
        {
            HideTrail();
            return;
        }
        _trail ??= CreateTrail();
        float length = Mathf.Min(step * TrailLengthRatio, TrailMaxLength) / scale;
        _trail.SetPointPosition(1, new Vector2(-length, 0f));
        // 線の色はグラデーション（白→透明）に陣営の色を掛けて出す
        _trail.Modulate = new Color(_shotColor, 1f);
        _trail.Visible = true;
    }

    /// <summary>
    /// 今の陣営の光の色
    /// </summary>
    private Color _shotColor;

    /// <summary>
    /// 尾の太さ（px）
    /// </summary>
    private const float TRAIL_WIDTH = 6f;

    /// <summary>
    /// 尾の色の付き方（先が濃く、後ろへ消える。全部の弾で共有する）
    /// </summary>
    private static readonly Gradient _trailGradient = new()
    {
        Offsets = new[] { 0f, 1f },
        Colors = new[] { new Color(1f, 1f, 1f, 0.9f), new Color(1f, 1f, 1f, 0f) },
    };

    private Line2D CreateTrail()
    {
        var trail = new Line2D
        {
            ShowBehindParent = true,
            Width = TRAIL_WIDTH,
            Gradient = _trailGradient,
            Points = new[] { Vector2.Zero, Vector2.Zero },
        };
        AddChild(trail);
        return trail;
    }

    private void HideTrail()
    {
        if (_trail != null)
        {
            _trail.Visible = false;
        }
    }

    private void OnAreaEntered(Area2D area)
    {
        // 撃った本人には当たらない（混乱した敵の弾）
        if (Shooter != null && area == Shooter)
        {
            return;
        }
        // 弾本体が当たったときは火花を散らす（爆風の当たり判定では出さない）
        if (BulletSprite2D.Visible)
        {
            SpawnHitSparks();
        }
        if (area is IBaseEnemy baseEnemy)
        {
            BulletLogic.Input(new BulletLogic.Input.EnemyHit(baseEnemy));
        }
        else
        {
            // Enemy以外のターゲット（Shipなど）に命中した場合
            BulletLogic.Input(new BulletLogic.Input.TargetHit());
        }
    }

    /// <summary>
    /// 命中の火花（飛んできた向きへ跳ね返るように散る）
    /// </summary>
    private void SpawnHitSparks()
    {
        Color color = IsPlayerOwned ? new Color(0.55f, 0.9f, 1f) : new Color(1f, 0.55f, 0.3f);
        SparkBurst.Spawn(
            GetViewport(),
            GlobalPosition,
            color,
            count: IsPlayerOwned ? 6 : 4,
            speed: 230f,
            lifetime: 0.22f,
            direction: -Direction,
            spreadDeg: 140f,
            width: 2f,
            flashRadius: (IsPlayerOwned ? 8f : 5f) * Mathf.Max(1f, Scale.X));
    }

    /// <summary>
    /// 画面外イベント
    /// </summary>
    private void OnScreenExited()
    {
        BulletLogic.Input(new BulletLogic.Input.Miss());
    }

    /// <summary>
    /// 弾丸ボディの表示/当たり判定切替
    /// </summary>
    /// <param name="flag">有効化フラグ</param>
    protected void SetBulletBodyEnabled(bool flag)
    {
        if (flag)
        {
            BulletSprite2D.Show();
            BulletCollisionShape2D.Disabled = false;
        }
        else
        {
            BulletSprite2D.Hide();
            BulletCollisionShape2D.Disabled = true;
        }
    }
}
