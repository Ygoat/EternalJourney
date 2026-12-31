namespace EternalJourney.Support.Companion.Escort;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Support.Common;
using EternalJourney.Support.Companion.State;
using Godot;

/// <summary>
/// 護衛機: 船のまわりを飛び続け、近づく敵にレーザーを当て続ける。研究を重ねると機体が増える
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Escort : BaseCompanion
{
    public override void _Notification(int what) => this.Notify(what);

    protected override CompanionLogic.Settings Settings => new(
        bonus => EscortSquad.For(bonus).Atk, AssistCatalog.ESCORT_INTERVAL, bonus => EscortSquad.For(bonus).Drones);

    /// <summary>
    /// 飛ぶ楕円の半径（px）と、1秒に回る角度（ラジアン）
    /// </summary>
    private static readonly Vector2 _orbit = new(210f, 236f);

    private const float ORBIT_SPEED = 1.1f;

    /// <summary>
    /// 機体の数が変わったとき、並び直すのにかける速さ（1秒に詰める割合）
    /// </summary>
    private const float ALIGN_RATE = 4f;

    /// <summary>
    /// 機体の中心から銃口までの距離（px）
    /// </summary>
    private const float MUZZLE = 16f;

    private static readonly Color _color = new(0.5f, 0.9f, 1f);

    /// <summary>
    /// 護衛機1機
    /// </summary>
    private sealed class Drone
    {
        public DroneBody Body { get; } = new() { Accent = _color, Scale = Vector2.One * 1.5f };

        public SupportBeam Beam { get; } = new(_color);

        /// <summary>先頭の機体から見た、輪の上の位置（ラジアン）</summary>
        public float Offset { get; set; }

        /// <summary>レーザーを当てている敵</summary>
        public Area2D? Target { get; set; }
    }

    private readonly List<Drone> _drones = new();

    private float _angle = -Mathf.Pi / 2f;

    protected override void OnCountChanged(int count)
    {
        while (_drones.Count < count)
        {
            var drone = new Drone { Offset = _drones.Count > 0 ? _drones[^1].Offset : 0f };
            AddChild(drone.Body);
            AddChild(drone.Beam);
            _drones.Add(drone);
        }
    }

    protected override void OnMoved(float delta)
    {
        _angle += ORBIT_SPEED * delta;
        for (int i = 0; i < _drones.Count; i++)
        {
            Drone drone = _drones[i];
            // 増えた機体は前の機体から分かれ、等間隔になるまで離れていく
            drone.Offset = Mathf.Lerp(drone.Offset, i * Mathf.Tau / _drones.Count, Mathf.Min(1f, ALIGN_RATE * delta));
            float angle = _angle + drone.Offset;
            drone.Body.Position = Vector2.FromAngle(angle) * _orbit;
            Aim(drone, angle, delta);
        }
    }

    /// <summary>
    /// 狙う敵へ機首を向けて光線をつなぐ。敵がいなければ、飛ぶ向きを向く
    /// </summary>
    private static void Aim(Drone drone, float angle, float delta)
    {
        DroneBody body = drone.Body;
        if (!InRange(drone))
        {
            drone.Target = null;
            drone.Beam.Visible = false;
            body.Rotation = (Vector2.FromAngle(angle + (Mathf.Pi / 2f)) * _orbit).Angle();
            return;
        }
        Vector2 target = drone.Target!.GlobalPosition;
        body.GlobalRotation = body.GlobalPosition.AngleToPoint(target);
        drone.Beam.Connect(body.GlobalPosition + (Vector2.FromAngle(body.GlobalRotation) * MUZZLE), target, delta);
    }

    /// <summary>
    /// 狙っている敵が、まだ届く所にいるか（倒れた敵はプールへ戻ってツリーから外れる）
    /// </summary>
    private static bool InRange(Drone drone) =>
        drone.Target is Area2D target && IsInstanceValid(target) && target.IsInsideTree()
            && drone.Body.GlobalPosition.DistanceTo(target.GlobalPosition) <= AssistCatalog.ESCORT_RANGE;

    protected override void OnAttacked(float atk)
    {
        foreach (Drone drone in _drones)
        {
            if (!InRange(drone))
            {
                drone.Target = EnemyQuery.Near(GetWorld2D(), drone.Body.GlobalPosition, AssistCatalog.ESCORT_RANGE, 1) is [Area2D found, ..]
                    ? found : null;
            }
            if (drone.Target is not IBaseEnemy enemy)
            {
                continue;
            }
            SparkBurst.Spawn(GetViewport(), drone.Target.GlobalPosition, _color, count: 3, speed: 150f, lifetime: 0.2f);
            enemy.TakeDamage(atk, DamageKind.Escort);
        }
    }
}
