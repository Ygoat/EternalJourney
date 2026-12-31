namespace EternalJourney.Bullet.Blast;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Bullet.Standard;
using EternalJourney.Bullet.Standard.State;
using EternalJourney.Bullet.Strategies.Collision;
using Godot;

/// <summary>
/// 爆発する弾インターフェース
/// </summary>
public interface IBlastBullet : IStandardBullet
{
}

/// <summary>
/// 爆発する弾。当たった後に、爆風の絵と当たり判定を出す。
/// 爆風のノードは重いので、爆発しない弾（StandardBullet）には持たせない
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BlastBullet : StandardBullet, IBlastBullet
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 爆風の色
    /// </summary>
    [Export]
    public Color BlastTint { get; set; } = Colors.White;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 爆風が続く時間を計るタイマー
    /// </summary>
    [Node]
    public ITimer BlastTimer { get; set; } = default!;

    /// <summary>
    /// 爆風の当たり判定
    /// </summary>
    [Node]
    public ICollisionShape2D BlastCollisionShape2D { get; set; } = default!;

    /// <summary>
    /// 爆風の絵
    /// </summary>
    [Node]
    public ISprite2D BlastSprite2D { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 爆風の絵の元の大きさ
    /// </summary>
    private Vector2 _blastSpriteScale = Vector2.One;

    /// <summary>
    /// 爆風が薄れていく動き
    /// </summary>
    private Tween? _blastFade;

    public override void OnResolved()
    {
        _blastSpriteScale = BlastSprite2D.Scale;
        BlastTimer.WaitTime = CollisionStrategy is ExplosionCollisionStrategy explosion ? explosion.BlastDuration : 0.5;
        BlastTimer.OneShot = true;
        BlastTimer.Timeout += OnBlastTimerTimeout;

        // ロジックは基底の OnResolved で始まるので、その前に登録する
        BulletBinding
            .OnState<BulletState.EmitWait>(_ => CallDeferred(nameof(SetBlastBodyEnabled), false))
            .OnState<BulletState.Blast>(_ =>
            {
                CallDeferred(nameof(SetBulletBodyEnabled), false);
                CallDeferred(nameof(SetBlastBodyEnabled), true);
                BlastTimer.Start();
            })
            .OnOutput((in BulletLogic.Output.RemoveSelf _) => CallDeferred(nameof(SetBlastBodyEnabled), false));
        base.OnResolved();
    }

    private void OnBlastTimerTimeout()
    {
        BulletLogic.Input(new BulletLogic.Input.BlastTimerTimeout());
    }

    /// <summary>
    /// 爆風の表示/当たり判定切替
    /// </summary>
    /// <param name="flag">有効化フラグ</param>
    private void SetBlastBodyEnabled(bool flag)
    {
        if (flag)
        {
            // 味方の爆風は、研究とスキルで広がる
            float radius = IsPlayerOwned ? BattleRepo.Research.Value.BlastRadiusMultiplier : 1f;
            BlastCollisionShape2D.Scale = Vector2.One * radius;
            BlastSprite2D.Scale = _blastSpriteScale * radius;
            BlastSprite2D.Show();
            // 爆風は当たり判定が続く間に薄れていく（終わるまで少しは見えるようにする）
            _blastFade?.Kill();
            _blastFade = CreateTween();
            _blastFade.TweenMethod(Callable.From<float>(a => BlastSprite2D.Modulate = new Color(BlastTint, a)), 0.95f, 0.2f, BlastTimer.WaitTime)
                .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            BlastCollisionShape2D.Disabled = false;
        }
        else
        {
            BlastSprite2D.Hide();
            BlastCollisionShape2D.Disabled = true;
        }
    }
}
