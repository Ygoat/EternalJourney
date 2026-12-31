namespace EternalJourney.Support.Sweep;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Support.Base;
using EternalJourney.Support.Base.State;
using Godot;

/// <summary>
/// 旋光: 光線が船のまわりを回り、通り過ぎた敵に1周で1回ずつ当たる
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SweepAssist : BaseAssist
{
    public override void _Notification(int what) => this.Notify(what);

    protected override AssistSpec Spec => AssistCatalog.Sweep;

    /// <summary>
    /// 光線の根元の、船の中心からの距離（px）
    /// </summary>
    private const float ROOT = 40f;

    /// <summary>
    /// 光線が伸びきるまで・縮みきるまでの時間（秒）
    /// </summary>
    private const float EXTEND_TIME = 0.25f;

    /// <summary>
    /// 中心が範囲の外にいる敵にも、端が触れれば当てる分（px）
    /// </summary>
    private const float TARGET_HALF_SIZE = 20f;

    private const float THICKNESS = 14f;

    /// <summary>
    /// 照射の音を鳴らすときの銃座の番号（どの武器枠とも重ならない値）
    /// </summary>
    private const int SOUND_STATION = -1;

    private static readonly Color _color = new(0.55f, 0.8f, 1f);

    private readonly Line2D _glow = new() { Width = THICKNESS * 2.6f, DefaultColor = new Color(_color, 0.3f) };

    private readonly Line2D _beam = new() { Width = THICKNESS, DefaultColor = _color.Lerp(Colors.White, 0.4f) };

    public override void _Ready()
    {
        foreach (Line2D line in new[] { _glow, _beam })
        {
            line.Material = PixelFx.Add;
            line.Points = new[] { new Vector2(ROOT, 0f), new Vector2(ROOT, 0f) };
            AddChild(line);
        }
    }

    protected override void OnBegun(float duration)
    {
        // 上から回り始める
        Rotation = -Mathf.Pi / 2f;
        BattleRepo.NotifyPlayerBeamChanged(SOUND_STATION, WeaponType.MegaBeam, active: true);
    }

    protected override void OnEnded()
    {
        base.OnEnded();
        BattleRepo.NotifyPlayerBeamChanged(SOUND_STATION, WeaponType.MegaBeam, active: false);
    }

    protected override void OnAdvanced(AssistLogic.Output.Advanced time)
    {
        float previous = Rotation;
        float current = previous + (time.Delta * Mathf.Tau / AssistCatalog.SWEEP_PERIOD);
        float length = Spec.Radius * Mathf.Min(1f, Mathf.Min(time.Elapsed, time.Remaining) / EXTEND_TIME);
        foreach (Area2D area in EnemyQuery.Near(GetWorld2D(), GlobalPosition, length + TARGET_HALF_SIZE, int.MaxValue))
        {
            Vector2 to = area.GlobalPosition - GlobalPosition;
            if (AssistCatalog.Passed(previous, current, to.Angle()))
            {
                ((IBaseEnemy)area).TakeDamage(Spec.Damage, DamageKind.Skill);
                SparkBurst.Spawn(GetViewport(), area.GlobalPosition, _color, count: 8, speed: 260f, lifetime: 0.25f);
            }
        }
        Rotation = current;
        _glow.SetPointPosition(1, new Vector2(Mathf.Max(ROOT, length), 0f));
        _beam.SetPointPosition(1, new Vector2(Mathf.Max(ROOT, length), 0f));
    }
}
