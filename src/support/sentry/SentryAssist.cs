namespace EternalJourney.Support.Sentry;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Support.Base;
using EternalJourney.Support.Base.State;
using EternalJourney.Support.Common;
using Godot;

/// <summary>
/// 防衛機: 2門の小型砲が船のまわりに付き、それぞれ近くの敵を撃つ
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SentryAssist : BaseAssist
{
    public override void _Notification(int what) => this.Notify(what);

    protected override AssistSpec Spec => AssistCatalog.Sentry;

    /// <summary>
    /// 砲の位置（船の左右。px）と、上下に漂う幅
    /// </summary>
    private const float OFFSET_X = 176f;

    private const float HOVER = 14f;

    /// <summary>
    /// 現れる時間（秒）
    /// </summary>
    private const float APPEAR_TIME = 0.35f;

    private static readonly Color _color = new(0.4f, 1f, 0.8f);

    private readonly List<DroneBody> _guns = new();

    public override void _Ready()
    {
        for (int i = 0; i < Spec.Count; i++)
        {
            var gun = new DroneBody { Accent = _color, Scale = Vector2.One * 1.4f, Rotation = -Mathf.Pi / 2f };
            AddChild(gun);
            _guns.Add(gun);
        }
    }

    protected override void OnAdvanced(AssistLogic.Output.Advanced time)
    {
        float appear = Mathf.Min(1f, time.Elapsed / APPEAR_TIME);
        for (int i = 0; i < _guns.Count; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            _guns[i].Position = new Vector2(side * OFFSET_X * appear, Mathf.Sin((time.Elapsed * 2.2f) + (i * Mathf.Pi)) * HOVER);
        }
    }

    protected override void OnAttacked()
    {
        var config = new SupportShot.Config(Spec.Damage, DamageKind.Skill, Speed: 760f, TurnRate: 240f, _color, Dots: 2);
        foreach (DroneBody gun in _guns)
        {
            if (EnemyQuery.Near(GetWorld2D(), gun.GlobalPosition, Spec.Radius, 1) is [Area2D enemy, ..])
            {
                float angle = gun.GlobalPosition.AngleToPoint(enemy.GlobalPosition);
                gun.GlobalRotation = angle;
                SupportShot.Fire(GetParent(), gun.GlobalPosition, angle, enemy, config);
            }
        }
    }
}
