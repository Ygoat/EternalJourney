namespace EternalJourney.Support.Companion.BladeRing;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Support.Companion.State;
using Godot;

/// <summary>
/// 刃輪: 回転する刃の輪が船を囲み、触れた敵を削り続ける
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BladeRing : BaseCompanion
{
    public override void _Notification(int what) => this.Notify(what);

    protected override CompanionLogic.Settings Settings => new(bonus => bonus.BladeAtk, AssistCatalog.BLADE_INTERVAL);

    /// <summary>
    /// 刃の数と、1秒に回る角度（ラジアン）
    /// </summary>
    private const int BLADES = 10;

    private const float SPIN = 2.4f;

    private static readonly Color _edge = new(0.9f, 0.95f, 1f);

    private static readonly Color _metal = new(0.42f, 0.5f, 0.62f);

    public override void _Draw()
    {
        PixelFx.DrawRing(this, Vector2.Zero, AssistCatalog.BLADE_RADIUS, 1, new Color(_metal, 0.45f));
        for (int i = 0; i < BLADES; i++)
        {
            DrawBlade(i * Mathf.Tau / BLADES);
        }
    }

    /// <summary>
    /// 回る向きへ反った、三日月の刃
    /// </summary>
    private void DrawBlade(float angle)
    {
        const int DOTS = 11;
        for (int i = 0; i < DOTS; i++)
        {
            float along = (float)i / (DOTS - 1);
            // 根元から先へ、外側に跳ね上がりながら細くなる
            float radius = AssistCatalog.BLADE_RADIUS - 8f + (along * along * 24f);
            Vector2 at = Vector2.FromAngle(angle + (along * 0.11f)) * radius;
            PixelFx.DrawDot(this, at, Mathf.RoundToInt(Mathf.Lerp(5f, 1f, along)), _metal.Lerp(_edge, along));
        }
    }

    protected override void OnMoved(float delta) => Rotation += SPIN * delta;

    protected override void OnAttacked(float atk)
    {
        float inner = AssistCatalog.BLADE_RADIUS - AssistCatalog.BLADE_WIDTH;
        foreach (Area2D area in EnemyQuery.Near(GetWorld2D(), GlobalPosition, AssistCatalog.BLADE_RADIUS + AssistCatalog.BLADE_WIDTH, int.MaxValue))
        {
            Vector2 to = area.GlobalPosition - GlobalPosition;
            if (to.Length() < inner)
            {
                continue;
            }
            ((IBaseEnemy)area).TakeDamage(atk, DamageKind.Escort);
            SparkBurst.Spawn(GetViewport(), area.GlobalPosition, _edge, count: 4, speed: 220f, lifetime: 0.2f,
                direction: to.Normalized().Orthogonal(), spreadDeg: 60f);
        }
    }
}
