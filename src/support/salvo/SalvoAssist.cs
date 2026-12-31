namespace EternalJourney.Support.Salvo;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Support.Base;
using EternalJourney.Support.Common;
using Godot;

/// <summary>
/// 斉射: 船の左右から、敵を追う弾をまとめて放つ
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SalvoAssist : BaseAssist
{
    public override void _Notification(int what) => this.Notify(what);

    protected override AssistSpec Spec => AssistCatalog.Salvo;

    /// <summary>
    /// 弾が出る場所の、船の中心からの距離（px）
    /// </summary>
    private const float MUZZLE = 74f;

    private static readonly Color _color = new(0.45f, 0.85f, 1f);

    protected override void OnAttacked()
    {
        IReadOnlyList<Area2D> targets = EnemyQuery.Near(GetWorld2D(), GlobalPosition, Spec.Radius, Spec.Count);
        var config = new SupportShot.Config(Spec.Damage, DamageKind.Skill, Speed: 520f, TurnRate: 420f, _color, Dots: 4);
        for (int i = 0; i < Spec.Count; i++)
        {
            // 斜め4方向へ飛び出してから、敵へ曲がる
            float angle = (i + 0.5f) * Mathf.Tau / Spec.Count;
            SupportShot.Fire(
                GetParent(), GlobalPosition + (Vector2.FromAngle(angle) * MUZZLE), angle,
                targets.Count > 0 ? targets[i % targets.Count] : null, config);
        }
        BattleRepo.NotifyPlayerWeaponFired(WeaponType.Homing);
    }
}
