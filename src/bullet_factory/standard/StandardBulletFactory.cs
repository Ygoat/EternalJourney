namespace EternalJourney.BulletFactory.Standard;

using System;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Bullet.Base;
using EternalJourney.Bullet.Standard;
using EternalJourney.Bullet.Standard.State;
using EternalJourney.BulletFactory.Standard.State;
using EternalJourney.Common.BaseFactory;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Pooling;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Weapon;
using Godot;

/// <summary>
/// スタンダード弾丸ファクトリインターフェース
/// </summary>
public interface IStandardBulletFactory
{
    /// <summary>
    /// 弾丸のコリジョンマスク（武器所有者に応じて設定される）
    /// </summary>
    uint BulletCollisionMask { get; set; }

    /// <summary>
    /// プレイヤー所有の弾丸を生成するか（デフォルト: true）
    /// </summary>
    bool IsPlayerBullet { get; set; }

    /// <summary>
    /// 撃つ機体（弾が撃った本人に当たらないよう、弾に覚えさせる）
    /// </summary>
    Node? Shooter { get; set; }

    /// <summary>
    /// 自機のどの武器の弾か（敵の弾なら null）
    /// </summary>
    WeaponSource? Source { get; set; }

    /// <summary>
    /// 撃つ敵の状態異常の持ち主（停止・混乱・照準のぶれなどに従う。船の武器は null）
    /// </summary>
    IStatusTarget? StatusOwner { get; set; }

    /// <summary>
    /// 発射間隔（秒）
    /// </summary>
    public float WaitTime { get; set; }

    /// <summary>
    /// 弾丸の拡大率（見た目・当たり判定の両方に反映される）
    /// </summary>
    public float BulletScale { get; set; }

    /// <summary>
    /// 射出する弾丸の威力倍率（武器特性のチャージ等）
    /// </summary>
    public float DamageMultiplier { get; set; }

    /// <summary>
    /// 射出する弾丸が、船に当たったときの威力の割合
    /// </summary>
    public float ShipDamageRate { get; set; }

    /// <summary>
    /// 集弾のばらつき（度）
    /// </summary>
    public float SpreadDeg { get; set; }

    /// <summary>
    /// 1回の射撃で扇状に撃つ弾の数
    /// </summary>
    public int PelletCount { get; set; }

    /// <summary>
    /// 扇状に撃つ弾どうしの角度（度）
    /// </summary>
    public float MultiShotSpreadDeg { get; set; }

    /// <summary>
    /// 弾丸を射出し終えたときのイベント（多連射でも1回）
    /// </summary>
    public event Action? Fired;

    /// <summary>
    /// 弾丸生成
    /// </summary>
    public void GenerateBullet();
}

/// <summary>
/// スタンダード弾丸ファクトリクラス（BaseFactoryを使用したリファクタリング版）
/// 重複コードを削減し、Godotエコシステムを活用した実装
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class StandardBulletFactory : BaseFactory<StandardBullet>, IStandardBulletFactory
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 弾丸シーンリソース
    /// </summary>
    [Export]
    public Resource BulletScene { get; set; } = default!;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float DamageMultiplier { get; set; } = 1f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float ShipDamageRate { get; set; } = 1f;

    /// <summary>
    /// 集弾のばらつき（度）。1発ごとに ±この値の半分だけ角度がずれる
    /// </summary>
    public float SpreadDeg { get; set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? Fired;

    /// <summary>
    /// 弾丸名称（弾丸の種類を指定）
    /// </summary>
    [Export]
    public string BulletName { get; set; } = default!;

    /// <summary>
    /// 弾丸の拡大率（見た目・当たり判定の両方に反映される）
    /// </summary>
    [Export]
    public float BulletScale { get; set; } = 1.0f;

    /// <summary>
    /// 多連射時の弾同士の角度差（度）
    /// </summary>
    [Export]
    public float MultiShotSpreadDeg { get; set; } = 8f;

    /// <summary>
    /// 1回の射撃で扇状に撃つ弾の数（拡散弾は複数）
    /// </summary>
    [Export]
    public int PelletCount { get; set; } = 1;

    #endregion Exports

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    #region State
    public StandardBulletFactoryLogic BulletFactoryLogic { get; set; } = default!;
    public LogicBlock.Binding BulletFactoryBind { get; set; } = default!;
    #endregion State

    /// <summary>
    /// 弾丸のコリジョンマスク（武器所有者に応じて設定される）
    /// </summary>
    public uint BulletCollisionMask { get; set; } = CollisionEntity.Enemy;

    /// <summary>
    /// プレイヤー所有の弾丸を生成するか（デフォルト: true）
    /// </summary>
    public bool IsPlayerBullet { get; set; } = true;

    /// <summary>
    /// 撃つ機体（弾が撃った本人に当たらないよう、弾に覚えさせる）
    /// </summary>
    public Node? Shooter { get; set; }

    /// <summary>
    /// 弾を撃つ船の武器（弾に覚えさせる。敵の武器は null）
    /// </summary>
    public WeaponSource? Source { get; set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IStatusTarget? StatusOwner { get; set; }

    /// <summary>
    /// シーンパスの取得（BaseFactory抽象メソッドの実装）
    /// </summary>
    /// <returns>弾丸シーンのパス</returns>
    protected override string GetScenePath()
    {
        return BulletScene?.ResourcePath ?? string.Empty;
    }

    /// <summary>
    /// プール可能なオブジェクトのセットアップ
    /// 弾丸がプールに返却される際のイベントを設定
    /// </summary>
    /// <param name="obj">セットアップする弾丸オブジェクト</param>
    protected override void SetupPoolableObject(StandardBullet obj)
    {
        // Removedイベントをプールへの返却処理に接続
        obj.Removed += OnRemoved;
        obj.CloneRequested += OnCloneRequested;
    }

    /// <summary>
    /// 作り置きしすぎた弾を見分ける
    /// </summary>
    private readonly PoolTrimmer _trimmer = new();

    protected override StandardBullet? AcquireFromPool()
    {
        StandardBullet? bullet = base.AcquireFromPool();
        _trimmer.Acquired(ActiveCount);
        return bullet;
    }

    /// <summary>
    /// 弾をプールに戻す。撃ち合いが落ち着いて余っている弾は、戻さずに解放する
    /// </summary>
    protected override void ReleaseToPool(StandardBullet obj)
    {
        if (_trimmer.IsSurplus(CreatedCount))
        {
            Discard(obj);
            return;
        }
        base.ReleaseToPool(obj);
    }

    /// <summary>
    /// セットアップ処理のオーバーライド
    /// </summary>
    public override void Setup()
    {
        base.Setup();
        BulletFactoryLogic = new StandardBulletFactoryLogic();
        BulletFactoryBind = BulletFactoryLogic.Bind();
    }

    /// <summary>
    /// 解決後処理（タイマー設定とロジックバインド）
    /// </summary>
    public override void OnResolved()
    {
        Timer.OneShot = true;
        Timer.WaitTime = WaitTime;
        Timer.Timeout += OnTimeout;

        BulletFactoryBind
            .OnOutput((in StandardBulletFactoryLogic.Output.Fire output) =>
            {
                StatusShot? shot = output.Shot;
                bool withSides = output.WithSides;
                Callable.From(() => BulletEmit(shot, withSides)).CallDeferred();
            })
            .OnOutput((in StandardBulletFactoryLogic.Output.StartCoolDown output) =>
            {
                StartTimer(output.IntervalScale);
            });

        BulletFactoryLogic.Set(BattleRepo);
        BulletFactoryLogic.Start<StandardBulletFactoryState.Ready>();
    }

    /// <summary>
    /// タイマー開始
    /// </summary>
    /// <param name="intervalScale">状態異常（感電）による発射間隔の倍率</param>
    private void StartTimer(float intervalScale)
    {
        Timer.WaitTime = WaitTime * intervalScale;
        base.StartTimer();
    }

    /// <summary>
    /// 弾丸生成
    /// </summary>
    public void GenerateBullet()
    {
        BulletFactoryLogic.Input(new StandardBulletFactoryLogic.Input.FireRequested(StatusOwner));
    }

    /// <summary>
    /// タイムアウト時の処理（クールダウン完了をロジックに通知）
    /// </summary>
    protected override void OnTimeout()
    {
        BulletFactoryLogic.Input(new StandardBulletFactoryLogic.Input.CoolDownComplete());
    }

    /// <summary>
    /// 弾丸射出
    /// プールから弾丸を取得してシーンツリーに追加し、射出処理を実行
    /// </summary>
    /// <param name="shot">状態異常を受けた敵の射撃（船の武器は null）</param>
    /// <param name="withSides">研究で増えた射線も撃つ回か</param>
    private void BulletEmit(StatusShot? shot, bool withSides)
    {
        // 遅延実行の間に持ち主（敵）がプールへ返却されていたら射出しない
        // （ツリー外に弾を追加すると Setup() が走らず、弾のロジックが未初期化になる）
        if (!IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        // 混乱・誤射ではほかの敵を直接狙い、照準がぶれているときは、撃つたびに角度がずれる
        float aim = shot?.Aim is IStatusTarget target ? GlobalPosition.AngleToPoint(target.GlobalPosition) : GlobalRotation;
        aim += Mathf.DegToRad(shot?.AimErrorDegrees ?? 0f);

        // 拡散弾は1回で複数発を扇状に撃つ。プレイヤーの弾は、研究の多連射で射線が増えるか、弾が強くなる
        int shots = Math.Max(1, PelletCount);
        ShotLines lines = IsPlayerBullet ? ShotLines.For(BattleRepo.Research.Value, shots) : ShotLines.None;
        float spread = Mathf.DegToRad(MultiShotSpreadDeg);
        bool emitted = false;
        for (int i = 0; i < shots; i++)
        {
            float offset = (i - (shots - 1) / 2f) * spread
                + Mathf.DegToRad((float)GD.RandRange(-SpreadDeg / 2f, SpreadDeg / 2f));
            if (!EmitOne(aim + offset, shot, lines.Power, lines.Size))
            {
                break;
            }
            emitted = true;
        }
        // 増えた射線は、本線の扇の外側に左右同じ数だけ出る
        for (int i = 0; withSides && i < lines.Sides; i++)
        {
            EmitOne(aim + ShotLines.SideAngle(i, (shots - 1) / 2f * spread), shot, lines.Power * lines.SideRate, lines.Size);
        }
        if (emitted)
        {
            Fired?.Invoke();
        }
    }

    /// <summary>
    /// 弾丸を1発射出する
    /// </summary>
    /// <param name="globalRotation">射出角度</param>
    /// <param name="shot">状態異常を受けた敵の射撃（船の武器は null）</param>
    /// <param name="rate">元の威力に対する割合</param>
    /// <param name="size">大きさの倍率</param>
    /// <returns>プールから取得できたか</returns>
    private bool EmitOne(float globalRotation, StatusShot? shot, float rate, float size)
    {
        // プールから弾丸を取得
        StandardBullet? bullet = AcquireFromPool();
        if (bullet == null)
            return false;

        // 陣営ごとのコリジョンレイヤーを適用（敵味方の弾が互いに当たらないようにする）。ほかの敵を狙う弾は、敵にだけ当たる
        bool atEnemy = shot?.Aim != null;
        bullet.CollisionLayer = IsPlayerBullet || atEnemy ? CollisionEntity.PlayerBullet : CollisionEntity.EnemyBullet;
        bullet.Shooter = Shooter;
        bullet.Source = Source?.Scaled(rate);
        bullet.IsClone = false;
        bullet.Payload = shot?.Payload ?? Array.Empty<StatusPayload>();
        // 武器所有者に応じたコリジョンマスクを適用
        bullet.CollisionMask = atEnemy ? CollisionEntity.Enemy : BulletCollisionMask;
        // プレイヤー所有フラグを適用
        bullet.IsPlayerOwned = IsPlayerBullet;
        // 弾丸サイズを適用（見た目・当たり判定の両方に反映される）
        float sizeMultiplier = IsPlayerBullet ? BattleRepo.Research.Value.BulletSizeMultiplier : 1f;
        bullet.Scale = Vector2.One * BulletScale * sizeMultiplier * size;
        // 威力倍率を適用（チャージ等）
        bullet.DamageMultiplier = DamageMultiplier * rate;
        bullet.ShipDamageRate = ShipDamageRate;

        // シーンツリーに追加（エネミー撃破後も弾丸が残るよう、IBattleRepoを提供する祖先ノードに追加）
        GetBulletContainer().AddChild(bullet);

        // 弾丸射出
        bullet.Emit(GlobalPosition, globalRotation);
        return true;
    }

    /// <summary>
    /// 分身の弾を生む。当たり判定の通知の最中なので、元の弾の値を写しておき、フレームの終わりに撃つ
    /// </summary>
    private void OnCloneRequested(StandardBullet origin, BulletLogic.Output.Clone clone)
    {
        Vector2 position = origin.GlobalPosition;
        Vector2 scale = origin.Scale;
        float damage = origin.DamageMultiplier * clone.Rate;
        WeaponSource? source = origin.Source?.Scaled(clone.Rate);
        uint layer = origin.CollisionLayer;
        uint mask = origin.CollisionMask;
        Callable.From(() =>
        {
            if (!IsInstanceValid(this) || !IsInsideTree() || AcquireFromPool() is not StandardBullet bullet)
            {
                return;
            }
            bullet.CollisionLayer = layer;
            bullet.CollisionMask = mask;
            // 当たったばかりの敵には、続けて当たらない
            bullet.Shooter = clone.From as Node;
            bullet.Source = source;
            bullet.IsClone = true;
            bullet.Payload = Array.Empty<StatusPayload>();
            bullet.IsPlayerOwned = IsPlayerBullet;
            bullet.Scale = scale;
            bullet.DamageMultiplier = damage;
            GetBulletContainer().AddChild(bullet);
            bullet.Emit(position, clone.Angle);
        }).CallDeferred();
    }

    /// <summary>
    /// IBattleRepoを提供する最も近い祖先ノードを取得する
    /// 弾丸をエネミーより長生きさせるために、エネミー外のノードに追加する
    /// </summary>
    private Node GetBulletContainer()
    {
        Node? current = GetParent();
        while (current != null)
        {
            if (current is IProvide<IBattleRepo>)
                return current;
            current = current.GetParent();
        }
        // フォールバック：自身を返す
        return this;
    }

    /// <summary>
    /// 弾丸除去イベントハンドラ
    /// 弾丸がシーンから削除された際にプールに返却
    /// </summary>
    /// <param name="bullet">除去された弾丸</param>
    private void OnRemoved(BaseBullet bullet)
    {
        // プールに返却
        if (bullet is StandardBullet standardBullet)
        {
            ReleaseToPool(standardBullet);
        }
    }
}
