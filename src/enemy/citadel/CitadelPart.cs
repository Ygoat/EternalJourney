namespace EternalJourney.Enemy.Citadel;

using System;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Bullet.Base;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Enemy.Base;
using EternalJourney.Enemy.Citadel.State;
using EternalJourney.Weapon.Standard;
using Godot;

/// <summary>
/// 部位破壊型ボスの砲台インターフェース
/// </summary>
public interface ICitadelPart : IBaseEnemy
{
    /// <summary>
    /// 壊したときのスコア
    /// </summary>
    int ScoreValue { get; }
}

/// <summary>
/// 部位破壊型ボスの砲台。本体の子として一緒に動き、単独で狙われ・壊れる
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class CitadelPart : BaseEnemy, ICitadelPart
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ICitadelPartLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;

    /// <summary>
    /// ボスの部位なので、雑魚としては数えない
    /// </summary>
    public override EnemyKind? Species => null;

    /// <summary>
    /// 状態異常は本体に溜まる
    /// </summary>
    public override IStatusTarget StatusHost => GetParent() as IStatusTarget ?? this;

    /// <summary>
    /// 壊れているか
    /// </summary>
    public bool IsBroken { get; private set; }

    /// <summary>
    /// 壊れたイベント（本体が受け取る）
    /// </summary>
    public event Action? Broken;
    #endregion State

    #region Exports
    [Export]
    public int ScoreValue { get; set; } = 100;

    [Export]
    public Texture2D IntactTexture { get; set; } = default!;

    [Export]
    public Texture2D WreckTexture { get; set; } = default!;
    #endregion Exports

    #region Nodes
    [Node]
    public ISprite2D Sprite2D { get; set; } = default!;

    [Node]
    public ISprite2D PixelGlow { get; set; } = default!;

    [Node("%EnemyDamageVisual")]
    public EnemyDamageVisual DamageVisual { get; set; } = default!;
    #endregion Nodes

    private Tween? _hitFlash;

    public override void Setup()
    {
        base.Setup();
        Logic = new CitadelPartLogic();
        Logic.Set(this as ICitadelPart);
        Binding = Logic.Bind();
        CollisionLayer = CollisionEntity.Enemy;
        CollisionMask = CollisionEntity.Ship | CollisionEntity.PlayerBullet;
    }

    public override void OnResolved()
    {
        base.OnResolved();
        Logic.Set(BattleRepo);
        foreach (IStandardWeapon weapon in GetChildren().OfType<IStandardWeapon>())
        {
            weapon.SetTargetMask(CollisionEntity.Ship);
            weapon.SetPlayerOwned(false);
        }
        Binding
            .OnOutput((in CitadelPartLogic.Output.CurrentDurChange output) =>
            {
                if (output.CurrentDur < Status.CurrentDur)
                {
                    HitFlash();
                }
                Status.CurrentDur = output.CurrentDur;
            })
            .OnOutput((in CitadelPartLogic.Output.DamageStageChanged output) => DamageVisual.SetStage(output.Stage))
            .OnOutput((in CitadelPartLogic.Output.BrokenChanged output) => ShowBroken(output.Broken));
        AreaEntered += OnAreaEntered;
        Logic.Start<CitadelPartState.Intact>();
        // 弾以外（レーザー・炎）で減った耐久も、毎フレーム見る
        SetPhysicsProcess(true);
    }

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);
        Logic.Input(new CitadelPartLogic.Input.PhysicsProcess());
    }

    /// <summary>
    /// 元どおりに直す
    /// </summary>
    public void Restore()
    {
        Status.CurrentDur = Status.MaxDur;
        Logic.Input(new CitadelPartLogic.Input.Restored());
    }

    private void ShowBroken(bool broken)
    {
        IsBroken = broken;
        Sprite2D.Texture = broken ? WreckTexture : IntactTexture;
        PixelGlow.Visible = !broken;
        // 壊れた後も当たっている炎などで、耐久が減り続けないようにする
        DamageTakenScale = broken ? 0f : 1f;
        // 残骸は狙われず、弾も素通りする（当たり判定は物理の処理中に変えられないため、フレームの終わりに変える）
        SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, broken ? 0u : CollisionEntity.Enemy);
        SetDeferred(CollisionObject2D.PropertyName.CollisionMask, broken ? 0u : CollisionEntity.Ship | CollisionEntity.PlayerBullet);
        foreach (IStandardWeapon weapon in GetChildren().OfType<IStandardWeapon>())
        {
            weapon.SetActive(!broken);
        }
        if (broken)
        {
            Broken?.Invoke();
        }
    }

    private void HitFlash()
    {
        _hitFlash?.Kill();
        _hitFlash = CreateTween();
        _hitFlash.TweenMethod(Callable.From<float>(v => Sprite2D.SelfModulate = new Color(1f + 2f * v, 1f + 2f * v, 1f + 2f * v)), 1f, 0f, 0.1f);
    }

    private void OnAreaEntered(Area2D area)
    {
        // 自分の撃った弾（混乱中）には当たらない
        if (area is IBaseBullet baseBullet && baseBullet.Shooter != this)
        {
            Logic.Input(new CitadelPartLogic.Input.BulletHit(baseBullet));
        }
    }

    // 注意: 本体ごとプールに返却されるたびにツリーから外れるため、OnExitTree では Logic / Binding を Dispose しない。
}
