namespace EternalJourney.Weapon.Standard;

using System;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Common.BaseEntity;
using EternalJourney.Common.Effects;
using EternalJourney.Battle.Domain;
using EternalJourney.BulletFactory.Standard;
using EternalJourney.Common.Traits;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Crew.Domain;
using EternalJourney.Radar;
using EternalJourney.Weapon.Base;
using EternalJourney.Weapon.Standard.State;
using EternalJourney.WeaponTrait;
using EternalJourney.Cores.Consts;
using Godot;

/// <summary>
/// スタンダード武器インターフェース
/// </summary>
public interface IStandardWeapon : IBaseWeapon
{
    /// <summary>
    /// レーダーの検知対象コリジョンマスクを設定する
    /// </summary>
    void SetTargetMask(uint mask);

    /// <summary>
    /// プレイヤー所有フラグを設定する
    /// </summary>
    void SetPlayerOwned(bool isPlayer);

    /// <summary>
    /// 攻撃の有効・無効を切り替える（無効の間は索敵せず、射撃しない）
    /// </summary>
    void SetActive(bool active);

    /// <summary>
    /// ハッキングの有無を切り替える（敵の武器がほかの敵を狙うようになる）
    /// </summary>
    void SetHacked(bool hacked);

    /// <summary>
    /// 状態異常（感電）による射撃間隔の倍率を設定する
    /// </summary>
    void SetFireIntervalScale(float scale);
}

/// <summary>
/// スタンダード武器クラス
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class StandardWeapon : BaseWeapon, IStandardWeapon, IStationWeapon
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    /// <summary>
    /// 武器ロジック
    /// </summary>
    public IStandardWeaponLogic StandardWeaponLogic { get; set; } = default!;

    /// <summary>
    /// 武器ロジックバインド
    /// </summary>
    public LogicBlock.Binding WeaponBind { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// ターゲット方向
    /// </summary>
    public Vector2 TargetDirection { get; set; } = default!;

    /// <summary>
    /// 武器方向
    /// </summary>
    public Vector2 WeaponDirection { get; set; } = default!;

    /// <summary>
    /// 回転速度
    /// </summary>
    [Export]
    public float RotationSpeed { get; set; } = 0.05f;

    /// <summary>
    /// 弾丸の拡大率（見た目・当たり判定の両方に反映される）
    /// </summary>
    [Export]
    public float BulletScale { get; set; } = 1.0f;

    /// <summary>
    /// 集弾のばらつき（度）。大きいほど弾がばらける
    /// </summary>
    [Export]
    public float SpreadDeg { get; set; } = 5f;

    /// <summary>
    /// 1回の射撃で扇状に撃つ弾の数（拡散弾）
    /// </summary>
    [Export]
    public int PelletCount { get; set; } = 1;

    /// <summary>
    /// 扇状に撃つ弾どうしの角度（度）
    /// </summary>
    [Export]
    public float PelletSpreadDeg { get; set; } = 8f;

    /// <summary>
    /// 武器特性（リロード・オーバーヒート・チャージ・バッテリー。未設定は特性なし）
    /// </summary>
    [Export]
    public WeaponTraitConfig? TraitConfig { get; set; }

    /// <summary>
    /// 敵が使うときの特性ゲージ容量の倍率（チャージは対象外）
    /// </summary>
    [Export]
    public float EnemyTraitCapacityScale { get; set; } = 0.5f;

    /// <summary>
    /// 銃座番号（船の武器は 0〜3。-1 はクルー不要＝敵の武器など）
    /// </summary>
    [Export]
    public int StationIndex { get; set; } = -1;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float MountAtkMultiplier { get; set; } = 1f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public WeaponType MountedType { get; set; }

    /// <summary>
    /// 武器の種類（クルーのパッシブの対象判定に使う）
    /// </summary>
    [Export]
    public WeaponKind Kind { get; set; } = WeaponKind.Bullet;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 弾丸ファクトリ
    /// </summary>
    [Node]
    public IStandardBulletFactory StandardBulletFactory { get; set; } = default!;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    [Node]
    public IMarker2D Marker2D { get; set; } = default!;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    [Node]
    public IMarker2D CenterMarker { get; set; } = default!;

    /// <summary>
    /// レーダー
    /// </summary>
    [Node]
    public IRadar Radar { get; set; } = default!;

    /// <summary>
    /// 武器特性
    /// </summary>
    [Node]
    public IWeaponTrait WeaponTrait { get; set; } = default!;

    /// <summary>
    /// マズルフラッシュ（演出）
    /// </summary>
    [Node]
    public Sprite2D MuzzleFlash { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    [Dependency]
    public ICrewRepo CrewRepo => this.DependOn<ICrewRepo>();
    #endregion Dependencies

    /// <summary>
    /// 銃座のクルーによる補正
    /// </summary>
    private CrewBonus _crewBonus = CrewBonus.None;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void Initialize()
    {
        // シーンで設定した発射間隔（Status.Spd）を上書きしない
        Status ??= new Status { Spd = 0.1f, MaxDur = 10.0f, CurrentDur = 10.0f };
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public override void OnReady()
    {
        base.OnReady();
        // Status.Spd 未設定（0）のシーンはファクトリ既定の間隔を基準にする（0 だと Timer に設定できず倍率も効かない）
        _baseFireInterval = Status.Spd > 0f ? Status.Spd : StandardBulletFactory.WaitTime;
        StandardBulletFactory.WaitTime = _baseFireInterval;
    }

    /// <summary>
    /// 基準の発射間隔（秒）
    /// </summary>
    private float _baseFireInterval;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public override void Setup()
    {
        base.Setup();
        // 武器ロジックインスタンス化
        StandardWeaponLogic = new StandardWeaponLogic();
        // 武器ロジックバインド
        WeaponBind = StandardWeaponLogic.Bind();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public override void OnResolved()
    {
        base.OnResolved();
        // 弾丸サイズを弾丸ファクトリへ橋渡し
        StandardBulletFactory.BulletScale = BulletScale;
        // 撃った機体を弾に覚えさせる（敵の武器なら持ち主の敵）
        StandardBulletFactory.Shooter = GetParent();
        StandardBulletFactory.SourceWeapon = StationIndex >= 0 ? MountedType : null;
        StandardBulletFactory.SpreadDeg = SpreadDeg;
        StandardBulletFactory.PelletCount = PelletCount;
        StandardBulletFactory.MultiShotSpreadDeg = PelletSpreadDeg;
        StandardBulletFactory.CanOmniShot = Kind == WeaponKind.Bullet;
        WeaponBind
            // Idling出力時
            .OnOutput((in StandardWeaponLogic.Output.Idling _) =>
            {
                // 物理処理無効化
                SetPhysicsProcess(false);
            })
            // Attacking出力時
            .OnOutput((in StandardWeaponLogic.Output.Attacking _) =>
            {
                // 物理処理有効化
                SetPhysicsProcess(true);
            });
        // 敵発見イベント
        Radar.Searched += OnSearched;
        // 敵未発見イベント
        Radar.NotSearched += OnNotSearched;
        // 武器ロジック初期状態開始
        StandardWeaponLogic.Start<StandardWeaponState.Idle>();

        BattleRepo.BuffChanged += UpdateWaitTime;
        BattleRepo.ResearchChanged += UpdateWaitTime;
        BattleRepo.ResearchChanged += ApplyLockTimeScale;
        _resolved = true;
        UpdateWaitTime();

        // 武器特性: 捕捉中かどうかを渡し、実際に撃ったら通知する（敵味方とも同じ特性が働く）
        WeaponTrait.EngagedProvider = () => StandardWeaponLogic.State is StandardWeaponState.Attack;
        ConfigureTrait();
        StandardBulletFactory.Fired += WeaponTrait.NotifyFired;
        StandardBulletFactory.Fired += OnBulletFired;

        // クルー: 銃座の操作者が変わったら補正を取り直す（銃座のない武器は購読しない）
        if (StationIndex >= 0)
        {
            CrewRepo.StationChanged += OnStationChanged;
            ApplyCrewBonus();
        }
    }

    /// <summary>
    /// 弾を撃ったときの演出（マズルフラッシュ。船の武器は効果音のために Repo へ通知する）
    /// </summary>
    private void OnBulletFired()
    {
        if (IsPlayerOwned)
        {
            BattleRepo.NotifyPlayerWeaponFired(MountedType);
        }
        MuzzleFlash.Visible = true;
        MuzzleFlash.Modulate = Colors.White;
        FlashLights.Flash(this, MuzzleFlash.GlobalPosition, new Color(1f, 0.85f, 0.55f), 46f, 0.8f, 0.1f);
        Tween tween = CreateTween();
        tween.TweenProperty(MuzzleFlash, "modulate:a", 0f, 0.08);
        tween.TweenCallback(Callable.From(() => MuzzleFlash.Visible = false));
        PlayRecoil();
    }

    /// <summary>
    /// 反動で砲身が下がる距離（px）
    /// </summary>
    private const float RECOIL_DISTANCE = 4f;

    /// <summary>
    /// 砲身の元の位置（最初の発射時に覚える）
    /// </summary>
    private Vector2? _gunHome;

    private Tween? _recoilTween;

    /// <summary>
    /// 撃った反動で砲身が一瞬後ろへ下がって戻る
    /// </summary>
    private void PlayRecoil()
    {
        if (GetNodeOrNull<Sprite2D>("Sprite2D") is not Sprite2D gun)
        {
            return;
        }
        _gunHome ??= gun.Position;
        _recoilTween?.Kill();
        gun.Position = _gunHome.Value + new Vector2(-RECOIL_DISTANCE, 0f);
        _recoilTween = CreateTween();
        _recoilTween.TweenProperty(gun, "position", _gunHome.Value, 0.12f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
    }

    /// <summary>
    /// 銃座の操作者の変化
    /// </summary>
    private void OnStationChanged(int station)
    {
        if (station == StationIndex)
        {
            ApplyCrewBonus();
        }
    }

    /// <summary>
    /// クルーの補正を発射間隔・リロード時間に反映する
    /// </summary>
    /// <summary>
    /// 撃てない時間に、クルーと研究（装填高速化）の補正を掛ける（プレイヤーの武器のみ研究が効く）
    /// </summary>
    private void ApplyLockTimeScale()
    {
        float research = IsPlayerOwned ? BattleRepo.Research.Value.LockTimeMultiplier : 1f;
        WeaponTrait.SetLockTimeScale(_crewBonus.LockTimeMultiplier * research);
    }

    private void ApplyCrewBonus()
    {
        _crewBonus = CrewRepo.BonusFor(StationIndex, Kind);
        UpdateWaitTime();
        ApplyLockTimeScale();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="delta"></param>
    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);

        // センターマーカーと発射口マーカーから武器の方向を計算
        WeaponDirection = CenterMarker.GlobalPosition.DirectionTo(Marker2D.GlobalPosition);
        // レーダーにて索敵された敵のうち一番近い敵のArea2Dを取得
        // ハッキング中は持ち主の敵自身も見えるので除く
        Node? owner = GetParent();
        Area2D? enemy = Radar.OnAreaEnemies.FirstOrDefault(area => area != owner);
        if (enemy != null)
        {
            // 敵の方向を取得
            TargetDirection = CenterMarker.GlobalPosition.DirectionTo(
                enemy is IBaseEntity entity ? entity.AimPointFrom(CenterMarker.GlobalPosition) : enemy.GlobalPosition);
            // LerpAngleで最短経路を補間（微振動なし）
            GlobalRotation = Mathf.LerpAngle(GlobalRotation, TargetDirection.Angle(), RotationSpeed);
        }
        // 武器特性で撃てない間（リロード・オーバーヒート・チャージ・充電中）は撃たない
        // 敵の数を報告（指揮官の配置判断に使う）
        CrewRepo.ReportThreat(StationIndex, Radar.OnAreaEnemies.Count);
        // 武器特性で撃てない間は撃たない（作業クルー不在時も自動攻撃モードで撃つ）
        if (!WeaponTrait.CanFire)
        {
            return;
        }
        // ハッキング中は狙う相手（ほかの敵）がいなければ撃たない
        if (_hacked && enemy == null)
        {
            return;
        }
        StandardBulletFactory.DamageMultiplier = WeaponTrait.DamageMultiplier * _crewBonus.AtkMultiplier * MountAtkMultiplier;
        // 射撃を行う
        Attack();
    }

    /// <summary>
    /// レーダーの検知対象コリジョンマスクを設定する
    /// </summary>
    public void SetTargetMask(uint mask)
    {
        Radar.TargetMask = mask;
        Radar.CollisionMask = mask;
        StandardBulletFactory.BulletCollisionMask = mask;
    }

    /// <summary>
    /// 攻撃の有効・無効を切り替える
    /// </summary>
    public void SetActive(bool active)
    {
        Radar.SetActive(active);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void StandDown() => Radar.SetActive(false);

    /// <summary>
    /// ハッキング中か
    /// </summary>
    private bool _hacked;

    /// <summary>
    /// 状態異常による射撃間隔の倍率
    /// </summary>
    private float _statusFireIntervalScale = 1f;

    public void SetHacked(bool hacked)
    {
        if (IsPlayerOwned || _hacked == hacked)
        {
            return;
        }
        _hacked = hacked;
        SetTargetMask(hacked ? CollisionEntity.Enemy : CollisionEntity.Ship);
        StandardBulletFactory.Hacked = hacked;
    }

    public void SetFireIntervalScale(float scale)
    {
        _statusFireIntervalScale = scale;
        if (_resolved)
        {
            UpdateWaitTime();
        }
    }

    public void SetPlayerOwned(bool isPlayer)
    {
        IsPlayerOwned = isPlayer;
        StandardBulletFactory.IsPlayerBullet = isPlayer;
        // 所有者が DI 解決後に変わった場合も、所有者に応じた発射間隔・特性へ更新する
        if (_resolved)
        {
            UpdateWaitTime();
            ConfigureTrait();
        }
    }

    /// <summary>
    /// 所有者に応じて武器特性を設定する（敵はゲージ容量を小さくし、ゲージは表示しない）
    /// </summary>
    private void ConfigureTrait()
    {
        WeaponTrait.GaugeVisible = IsPlayerOwned;
        WeaponTrait.Configure(TraitConfig, IsPlayerOwned ? 1f : EnemyTraitCapacityScale);
    }

    /// <summary>
    /// DI 解決済みか（BattleRepo を参照できるか）
    /// </summary>
    private bool _resolved;

    private void UpdateWaitTime()
    {
        StandardBulletFactory.WaitTime = IsPlayerOwned
            ? _baseFireInterval / (1f + BattleRepo.Buff.FireRate) * BattleRepo.Research.Value.FireIntervalMultiplier * _crewBonus.FireIntervalMultiplier
            : _baseFireInterval * BattleRepo.Buff.EnemyFireIntervalMultiplier * _statusFireIntervalScale;
    }

    // 注意: プール運用される敵の子として、返却のたびにツリーから外れるため、OnExitTree では Dispose / 購読解除をしない。

    public override void Attack()
    {
        StandardBulletFactory.GenerateBullet();
    }

    /// <summary>
    /// 敵発見イベントファンクション
    /// </summary>
    public void OnSearched()
    {
        // StartAttackを入力
        StandardWeaponLogic.Input(new StandardWeaponLogic.Input.StartAttack());
    }

    /// <summary>
    /// 敵未発見イベントファンクション
    /// </summary>
    public void OnNotSearched()
    {
        // StartIdleを入力
        StandardWeaponLogic.Input(new StandardWeaponLogic.Input.StartIdle());
        CrewRepo.ReportThreat(StationIndex, 0);
    }

    /// <summary>
    /// シグモイド関数
    /// x->0の時、f(x)=0
    /// x->正の無限大の時、f(x)->1
    /// x->負の無限大の時、f(x)->-1
    /// </summary>
    /// <param name="k"></param>
    /// <param name="x"></param>
    /// <returns></returns>
    public float Sigmoid(double k, double x)
    {
        return (float)(2 * ((1 / (1 + Math.Pow(2.7, -k * x))) - (1 / 2)));
    }
}
