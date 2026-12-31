namespace EternalJourney.Support.SlowField;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Support.Base;
using EternalJourney.Support.Base.State;
using Godot;

/// <summary>
/// 鈍化: 敵と敵の弾が遅くなる範囲を見せる（遅くするのは BattleRepo.SlowScaleAt）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SlowFieldAssist : BaseAssist
{
    public override void _Notification(int what) => this.Notify(what);

    protected override AssistSpec Spec => AssistCatalog.Slowdown;

    private const float FADE_TIME = 0.4f;

    /// <summary>
    /// 効く範囲の半径（px）
    /// </summary>
    private const float RADIUS = Battle.Domain.BattleRepo.SLOW_RADIUS;

    private static readonly Color _color = new(0.45f, 0.75f, 1f);

    private float _elapsed;

    public override void _Ready() => Material = PixelFx.Add;

    protected override void OnAdvanced(AssistLogic.Output.Advanced time)
    {
        _elapsed = time.Elapsed;
        Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, Mathf.Min(time.Elapsed, time.Remaining) / FADE_TIME));
        QueueRedraw();
    }

    public override void _Draw()
    {
        PixelFx.DrawDisc(this, Vector2.Zero, RADIUS, new Color(_color, 0.07f));
        PixelFx.DrawRing(this, Vector2.Zero, RADIUS, 2, new Color(_color, 0.7f));
        // 内側へゆっくり縮む輪で、引き止める力を見せる
        for (int i = 0; i < 3; i++)
        {
            float rate = 1f - (((_elapsed * 0.35f) + (i / 3f)) % 1f);
            PixelFx.DrawRing(this, Vector2.Zero, RADIUS * rate, 1, new Color(_color, 0.35f * rate));
        }
    }
}
