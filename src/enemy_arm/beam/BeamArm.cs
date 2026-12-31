namespace EternalJourney.EnemyArm.Beam;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Enemy.Lancer;
using EternalJourney.EnemyArm.Base;
using Godot;

/// <summary>
/// レーザー砲インターフェース
/// </summary>
public interface IBeamArm : IEnemyArm;

/// <summary>
/// レーザー砲。船を追って照射するか（SweepDeg = 0）、端から端へ薙ぎ払う
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BeamArm : EnemyArm, IBeamArm
{
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>
    /// 船体に当たらないときに、レーザーを伸ばす長さ（px）
    /// </summary>
    private const float MAX_LENGTH = 1500f;

    #region Exports
    /// <summary>
    /// 薙ぎ払う角度の半分（度。0 なら薙ぎ払わずに狙い続ける）
    /// </summary>
    [Export]
    public float SweepDeg { get; set; }

    /// <summary>
    /// 船を追って砲を向ける速さ（ラジアン/秒）
    /// </summary>
    [Export]
    public float TurnSpeed { get; set; } = 2.4f;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 溜めの光・予告線・レーザー（砲口に置く）
    /// </summary>
    [Node]
    public LancerBeam Beam { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 薙ぎ払う向き（撃つたびに入れ替わる）
    /// </summary>
    private float _side = 1f;

    public override Vector2? StruckPoint() =>
        Hull.RayHit(Beam.GlobalPosition, Vector2.FromAngle(GlobalRotation), MAX_LENGTH);

    protected override void Aim(float progress, float delta)
    {
        float target = GlobalPosition.DirectionTo(Hull.Center).Angle();
        if (SweepDeg > 0f)
        {
            // 動き始めと終わりをゆるめて、振り抜く
            float eased = progress * progress * (3f - (2f * progress));
            target += _side * Mathf.DegToRad(SweepDeg) * Mathf.Lerp(-1f, 1f, eased);
        }
        GlobalRotation = Mathf.RotateToward(GlobalRotation, target, TurnSpeed * delta);
        if (Beam.IsActive)
        {
            Beam.AimAt(StruckPoint() ?? Beam.GlobalPosition + (Vector2.FromAngle(GlobalRotation) * MAX_LENGTH));
        }
    }

    protected override void ShowCharge(float ratio) => Beam.SetCharge(ratio);

    protected override void ShowFiring(bool active)
    {
        Beam.SetFiring(active);
        if (!active)
        {
            _side = -_side;
        }
    }
}
