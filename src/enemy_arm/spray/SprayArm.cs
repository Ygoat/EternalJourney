namespace EternalJourney.EnemyArm.Spray;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Common.Effects;
using EternalJourney.EnemyArm.Base;
using Godot;

/// <summary>
/// 放射器インターフェース
/// </summary>
public interface ISprayArm : IEnemyArm;

/// <summary>
/// 放射器（火炎・毒霧・冷気）。近い距離を扇状に焼き続ける
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SprayArm : EnemyArm, ISprayArm
{
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>
    /// 炎が端まで伸びる時間（秒）
    /// </summary>
    private const float EXTEND_DURATION = 0.35f;

    /// <summary>
    /// 船体の縁に当たった炎を、どこまで重ねて見せるか（px）
    /// </summary>
    private const float OVERLAP = 26f;

    #region Exports
    /// <summary>
    /// 届く距離（px）
    /// </summary>
    [Export]
    public float Reach { get; set; } = 220f;

    /// <summary>
    /// 扇の開き（度）
    /// </summary>
    [Export]
    public float SpreadDeg { get; set; } = 44f;

    /// <summary>
    /// 船を追って向きを変える速さ（ラジアン/秒）
    /// </summary>
    [Export]
    public float TurnSpeed { get; set; } = 3f;

    /// <summary>
    /// 予告の扇と、溜めの光の色
    /// </summary>
    [Export]
    public Color Color { get; set; } = new(1f, 0.55f, 0.2f);

    /// <summary>
    /// 放射の本体・芯・火の粉の色の移り変わり
    /// </summary>
    [Export]
    public Gradient ConeRamp { get; set; } = default!;

    [Export]
    public Gradient CoreRamp { get; set; } = default!;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 放射の本体（大きな炎・霧の塊）
    /// </summary>
    [Node]
    public CpuParticles2D ConeParticles { get; set; } = default!;

    /// <summary>
    /// 放射の芯（明るく細い流れ）
    /// </summary>
    [Node]
    public CpuParticles2D CoreParticles { get; set; } = default!;

    /// <summary>
    /// 飛び散る火の粉・しずく
    /// </summary>
    [Node]
    public CpuParticles2D EmberParticles { get; set; } = default!;

    /// <summary>
    /// 放射の根元
    /// </summary>
    [Node]
    public Marker2D Muzzle { get; set; } = default!;
    #endregion Nodes

    private float _charge;

    /// <summary>
    /// 炎の伸び具合（0〜1）
    /// </summary>
    private float _extent;

    private bool _firing;

    private float _time;

    public override void OnResolved()
    {
        base.OnResolved();
        // 粒の層ごとの、扇に対する広がりの割合
        SetUp(ConeParticles, ConeRamp, 0.5f);
        SetUp(CoreParticles, CoreRamp, 0.2f);
        SetUp(EmberParticles, CoreRamp, 0.6f);
        SetLength(Reach);
    }

    private void SetUp(CpuParticles2D layer, Gradient ramp, float spreadRate)
    {
        layer.ColorRamp = ramp;
        layer.Spread = SpreadDeg * spreadRate;
        layer.Emitting = false;
    }

    /// <summary>
    /// 粒が届く距離を決める
    /// </summary>
    private void SetLength(float length)
    {
        foreach ((CpuParticles2D layer, float rate) in new[] { (ConeParticles, 1f), (CoreParticles, 0.8f), (EmberParticles, 1.2f) })
        {
            layer.InitialVelocityMax = length * rate / (float)layer.Lifetime;
            layer.InitialVelocityMin = layer.InitialVelocityMax * 0.72f;
        }
    }

    public override Vector2? StruckPoint() =>
        SprayStrike.Find(Hull, Muzzle.GlobalPosition, GlobalRotation, SpreadDeg, Reach * _extent);

    protected override void Aim(float progress, float delta)
    {
        GlobalRotation = Mathf.RotateToward(GlobalRotation, GlobalPosition.DirectionTo(Hull.Center).Angle(), TurnSpeed * delta);
        _extent = _firing ? Mathf.MoveToward(_extent, 1f, delta / EXTEND_DURATION) : 0f;
        _time += delta;
        if (_firing)
        {
            // 炎は船体の縁で止まる（船内まで入り込んで見えないようにする）
            float gap = StruckPoint() is Vector2 point ? Muzzle.GlobalPosition.DistanceTo(point) : Reach;
            SetLength(Mathf.Min(Reach, gap + OVERLAP));
        }
        if (_charge > 0f)
        {
            QueueRedraw();
        }
    }

    protected override void ShowCharge(float ratio)
    {
        _charge = ratio;
        QueueRedraw();
    }

    protected override void ShowFiring(bool active)
    {
        _firing = active;
        _extent = 0f;
        ConeParticles.Emitting = active;
        CoreParticles.Emitting = active;
        EmberParticles.Emitting = active;
    }

    /// <summary>
    /// 溜めている間の、届く範囲の予告と種火
    /// </summary>
    public override void _Draw()
    {
        if (_charge <= 0f)
        {
            return;
        }
        Vector2 from = Muzzle.Position;
        var line = new Color(Color, 0.2f + (0.6f * _charge));
        float half = Mathf.DegToRad(SpreadDeg / 2f);
        for (float at = 14f + (_time * 120f % 18f); at < Reach; at += 18f)
        {
            PixelFx.DrawDot(this, from + (Vector2.FromAngle(half) * at), 2, line);
            PixelFx.DrawDot(this, from + (Vector2.FromAngle(-half) * at), 2, line);
        }
        float pulse = 1f + (0.2f * Mathf.Sin(_time * 38f));
        PixelFx.DrawDisc(this, from, 12f * _charge * pulse, new Color(Color, 0.7f));
        PixelFx.DrawDisc(this, from, 6f * _charge * pulse, new Color(1f, 0.97f, 0.85f));
    }
}
