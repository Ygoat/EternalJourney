namespace EternalJourney.Support.Bombard;

using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Support.Base;
using Godot;

/// <summary>
/// 爆撃: 敵が最も集まっている場所へ爆弾を落とす
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BombardAssist : BaseAssist
{
    public override void _Notification(int what) => this.Notify(what);

    protected override AssistSpec Spec => AssistCatalog.Bombard;

    /// <summary>
    /// 落ちてくるまでの時間（秒）
    /// </summary>
    private const float FALL_TIME = 0.35f;

    /// <summary>
    /// 敵を探す範囲（px）
    /// </summary>
    private const float SEARCH_RANGE = 700f;

    protected override void OnAttacked()
    {
        Rect2 screen = GetViewportRect();
        Vector2[] enemies = EnemyQuery.Near(GetWorld2D(), GlobalPosition, SEARCH_RANGE, int.MaxValue)
            .Select(area => area.GlobalPosition).Where(screen.HasPoint).ToArray();
        int index = AssistCatalog.DensestIndex(enemies.Select(p => (p.X, p.Y)).ToArray(), Spec.Radius);
        if (index < 0)
        {
            return;
        }
        Vector2 point = enemies[index];
        var marker = new BombMarker { TopLevel = true, Position = point, Radius = Spec.Radius };
        GetParent().AddChild(marker);
        Tween tween = marker.CreateTween();
        tween.TweenMethod(Callable.From<float>(fall => marker.Fall = fall), 0f, 1f, FALL_TIME).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenCallback(Callable.From(() =>
        {
            BattleRepo.RequestBlast(new BlastRequest(point, Spec.Radius, Spec.Damage, Heavy: true, Kind: DamageKind.Skill));
            FlashLights.Flash(this, point, new Color(1f, 0.7f, 0.35f), Spec.Radius * 2f, 1.6f, 0.3f);
            marker.QueueFree();
        }));
    }
}
