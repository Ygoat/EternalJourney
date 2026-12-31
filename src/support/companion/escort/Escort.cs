namespace EternalJourney.Support.Companion.Escort;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Support.Common;
using EternalJourney.Support.Companion.State;
using Godot;

/// <summary>
/// 護衛機: 船のまわりを飛び続け、近づく敵を撃つ
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Escort : BaseCompanion
{
    public override void _Notification(int what) => this.Notify(what);

    protected override CompanionLogic.Settings Settings => new(bonus => bonus.EscortAtk, AssistCatalog.ESCORT_INTERVAL);

    /// <summary>
    /// 飛ぶ楕円の半径（px）と、1秒に回る角度（ラジアン）
    /// </summary>
    private static readonly Vector2 _orbit = new(210f, 236f);

    private const float ORBIT_SPEED = 1.1f;

    private static readonly Color _color = new(0.5f, 0.9f, 1f);

    private readonly DroneBody _body = new() { Accent = _color, Scale = Vector2.One * 1.5f };

    private float _angle = -Mathf.Pi / 2f;

    public override void _Ready() => AddChild(_body);

    protected override void OnMoved(float delta)
    {
        _angle += ORBIT_SPEED * delta;
        Vector2 next = Vector2.FromAngle(_angle) * _orbit;
        _body.Rotation = (next - _body.Position).Angle();
        _body.Position = next;
    }

    protected override void OnAttacked(float atk)
    {
        Vector2 from = _body.GlobalPosition;
        if (EnemyQuery.Near(GetWorld2D(), from, AssistCatalog.ESCORT_RANGE, 1) is [Area2D enemy, ..])
        {
            SupportShot.Fire(GetParent(), from, from.AngleToPoint(enemy.GlobalPosition), enemy,
                new SupportShot.Config(atk, DamageKind.Escort, Speed: 700f, TurnRate: 300f, _color));
        }
    }
}
