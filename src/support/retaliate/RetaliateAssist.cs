namespace EternalJourney.Support.Retaliate;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Support.Base;
using EternalJourney.Support.Common;
using Godot;

/// <summary>
/// 報復: 攻撃を受けるたびに、船から衝撃波を放つ
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class RetaliateAssist : BaseAssist
{
    public override void _Notification(int what) => this.Notify(what);

    protected override AssistSpec Spec => AssistCatalog.Retaliate;

    private const float RING_TIME = 0.35f;

    private static readonly Color _color = new(1f, 0.45f, 0.35f);

    protected override void OnBegun(float duration) => ShockRing.Spawn(GetParent(), GlobalPosition, Spec.Radius * 0.7f, _color, RING_TIME);

    protected override void OnAttacked()
    {
        Vector2 center = GlobalPosition;
        ShockRing.Spawn(GetParent(), center, Spec.Radius, _color, RING_TIME);
        FlashLights.Flash(this, center, _color, Spec.Radius, 1.2f, 0.25f);
        // 船の被弾の処理の最中なので、敵を調べるのはフレームの終わりにする
        Callable.From(() =>
        {
            if (!IsInsideTree())
            {
                return;
            }
            foreach (Area2D area in EnemyQuery.Near(GetWorld2D(), center, Spec.Radius, int.MaxValue))
            {
                ((IBaseEnemy)area).TakeDamage(Spec.Damage, DamageKind.Skill);
            }
        }).CallDeferred();
    }
}
