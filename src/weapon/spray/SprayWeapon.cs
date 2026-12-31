namespace EternalJourney.Weapon.Spray;

using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Weapon.Continuous;
using Godot;

/// <summary>
/// 放射武器インターフェース
/// </summary>
public interface ISprayWeapon : IContinuousWeapon;

/// <summary>
/// 放射武器クラス（火炎放射・冷気放射など、扇状に広がって照射し続ける）
/// 到達距離の伸びる速さは ExtendSpeed、最大射程は MaxReach で指定する
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SprayWeapon : ContinuousWeapon, ISprayWeapon
{
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>
    /// この射程未満では扇形を作らない（頂点が潰れるため）
    /// </summary>
    private const float MIN_RANGE = 1f;

    #region Exports
    /// <summary>
    /// 扇の開き角度（度）
    /// </summary>
    [Export]
    public float SpreadAngle { get; set; } = 50f;

    /// <summary>
    /// 円弧の分割数
    /// </summary>
    [Export]
    public int ArcSegments { get; set; } = 12;

    /// <summary>
    /// 放射の粒が飛ぶ時間（秒）。到達距離をこの時間で割って初速にする
    /// </summary>
    [Export]
    public float ParticleLifetime { get; set; } = 0.45f;

    /// <summary>
    /// 放射の範囲を照らす光の色（火炎は橙、冷気は青白）
    /// </summary>
    [Export]
    public Color GlowColor { get; set; } = new(1f, 0.5f, 0.12f, 0.75f);
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 扇形の当たり判定（見た目には出さない）
    /// </summary>
    [Node]
    public CollisionPolygon2D ConeShape { get; set; } = default!;

    /// <summary>
    /// 放射の本体（大きな炎・冷気の塊）
    /// </summary>
    [Node]
    public CpuParticles2D ConeParticles { get; set; } = default!;

    /// <summary>
    /// 放射の芯（明るく細い流れ）
    /// </summary>
    [Node]
    public CpuParticles2D CoreParticles { get; set; } = default!;

    /// <summary>
    /// 放射の後に残る煙・もや
    /// </summary>
    [Node]
    public CpuParticles2D SmokeParticles { get; set; } = default!;

    /// <summary>
    /// 飛び散る火の粉・氷の粒
    /// </summary>
    [Node]
    public CpuParticles2D EmberParticles { get; set; } = default!;

    /// <summary>
    /// 銃口の光
    /// </summary>
    [Node]
    public Sprite2D MuzzleGlow { get; set; } = default!;

    /// <summary>
    /// 放射の範囲を照らす光（扇形。根元が明るく先へ行くほど薄れる）
    /// </summary>
    [Node]
    public Polygon2D ConeGlow { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 粒の層ごとの設定（届く距離の割合・扇に対する広がりの割合）
    /// </summary>
    private (CpuParticles2D Layer, float ReachRatio, float SpreadRatio)[] Layers => new[]
    {
        (SmokeParticles, 1.15f, 0.6f),
        (ConeParticles, 1f, 0.5f),
        (CoreParticles, 0.75f, 0.22f),
        (EmberParticles, 1.3f, 0.65f),
    };

    public override void OnResolved()
    {
        base.OnResolved();

        foreach ((CpuParticles2D layer, _, _) in Layers)
        {
            layer.Emitting = false;
        }
        SetAngle(SpreadAngle);
        DamageArea.ShareOf = ShareOf;
        ConeParticles.Lifetime = ParticleLifetime;
        MuzzleGlow.Visible = false;
        ConeGlow.Visible = false;
    }

    /// <summary>
    /// 全周に広がるときの粒の量の倍率（同じ量のままだと、まばらになる）
    /// </summary>
    private const float RING_PARTICLE_RATE = 2.2f;

    /// <summary>
    /// 全周に広がるときの光の強さの割合
    /// </summary>
    private const float RING_GLOW_RATE = 0.3f;

    /// <summary>
    /// 全周に広がるときの炎・冷気の塊の濃さ
    /// </summary>
    private const float RING_FLAME_ALPHA = 0.8f;

    /// <summary>
    /// 円弧の分割数の上限
    /// </summary>
    private const int MAX_SEGMENTS = 24;

    /// <summary>
    /// もともと広い放射も、進化の最初の段階から広がるようにする倍率
    /// </summary>
    private const float MIN_WIDEN_RATE = 1.5f;

    /// <summary>
    /// もとの扇に入っているかを調べるときの、敵の大きさの半分の目安（px）
    /// </summary>
    private const float TARGET_HALF_SIZE = 20f;

    /// <summary>
    /// 今の扇の開き角度（度。進化で広がる）
    /// </summary>
    private float _angle;

    /// <summary>
    /// 粒の層ごとの元の量（広がるときに増やすので、元に戻すために覚える）
    /// </summary>
    private int[]? _amounts;

    /// <summary>
    /// 進化「全周放射」を反映した、扇の開き角度
    /// </summary>
    private float CurrentAngle()
    {
        int widened = StepOf(Evolution.RingSpray).Amount;
        return widened == 0 ? SpreadAngle : Mathf.Min(ConeGeometry.FULL_CIRCLE, Mathf.Max(widened, SpreadAngle * MIN_WIDEN_RATE));
    }

    /// <summary>
    /// 扇の広がりに粒と光を合わせる
    /// </summary>
    private void SetAngle(float angle)
    {
        _angle = angle;
        // 元の扇で 0、全周で 1
        float wide = Mathf.InverseLerp(SpreadAngle, ConeGeometry.FULL_CIRCLE, angle);
        _amounts ??= Layers.Select(l => l.Layer.Amount).ToArray();
        for (int i = 0; i < Layers.Length; i++)
        {
            (CpuParticles2D layer, _, float spreadRatio) = Layers[i];
            layer.Spread = Mathf.Lerp(SpreadAngle * spreadRatio, 180f, wide);
            layer.Amount = (int)(_amounts[i] * Mathf.Lerp(1f, RING_PARTICLE_RATE, wide));
        }
        // 船の上にも重なるので、船内が見えるよう光を弱める
        ConeGlow.Color = new Color(GlowColor, GlowColor.A * Mathf.Lerp(1f, RING_GLOW_RATE, wide));
        CoreParticles.Modulate = new Color(1f, 1f, 1f, Mathf.Lerp(1f, RING_GLOW_RATE, wide));
        ConeParticles.Modulate = new Color(1f, 1f, 1f, Mathf.Lerp(1f, RING_FLAME_ALPHA, wide));
        // 光の絵は右半分の扇用なので、後ろまで回る分は折り返して使う
        ConeGlow.TextureRepeat = angle > 180f ? TextureRepeatEnum.Mirror : TextureRepeatEnum.ParentNode;
    }

    /// <summary>
    /// 敵ごとの威力の割合（元の扇の中はそのまま、進化で広がった所は抑える）
    /// </summary>
    private float ShareOf(Area2D area)
    {
        if (_angle <= SpreadAngle)
        {
            return 1f;
        }
        Vector2 to = area.GlobalPosition - GlobalPosition;
        float off = Mathf.Abs(Mathf.AngleDifference(GlobalRotation, to.Angle()));
        float margin = Mathf.Atan2(TARGET_HALF_SIZE, to.Length());
        return off <= (Mathf.DegToRad(SpreadAngle) / 2f) + margin ? 1f : StepOf(Evolution.RingSpray).Rate;
    }

    /// <summary>
    /// 今の角度に合わせた、円弧の分割数
    /// </summary>
    private int Segments => Mathf.Clamp(Mathf.CeilToInt(ArcSegments * _angle / SpreadAngle), ArcSegments, Mathf.Max(ArcSegments, MAX_SEGMENTS));

    protected override void OnReachChanged(float reach)
    {
        if (reach < MIN_RANGE)
        {
            return;
        }
        float angle = CurrentAngle();
        if (angle != _angle)
        {
            SetAngle(angle);
        }

        ConeShape.Polygon = ConeGeometry.Build(reach, _angle, Segments);
        UpdateGlow(reach);
        // 粒が層ごとの到達距離まで届く初速にする
        foreach ((CpuParticles2D layer, float reachRatio, _) in Layers)
        {
            float speed = reach * reachRatio / (float)layer.Lifetime;
            layer.InitialVelocityMin = speed * 0.75f;
            layer.InitialVelocityMax = speed;
            layer.Emitting = true;
        }
        MuzzleGlow.Visible = true;
    }

    protected override void OnChannelEnded()
    {
        foreach ((CpuParticles2D layer, _, _) in Layers)
        {
            layer.Emitting = false;
        }
        MuzzleGlow.Visible = false;
        ConeGlow.Visible = false;
    }

    /// <summary>
    /// 範囲の光を届く距離に合わせる（少し広めの扇にして、炎の外側まで照らす）
    /// </summary>
    private void UpdateGlow(float reach)
    {
        float glowReach = reach * 1.1f;
        Vector2[] points = ConeGeometry.Build(glowReach, _angle * 1.15f, Segments);
        // 根元（扇の頂点）を中心とする放射状のグラデーションを貼る（距離が遠いほど薄い）
        Vector2 textureSize = ConeGlow.Texture?.GetSize() ?? Vector2.One;
        var uv = new Vector2[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            uv[i] = new Vector2(points[i].X / glowReach * textureSize.X, (0.5f + points[i].Y / (2f * glowReach)) * textureSize.Y);
        }
        ConeGlow.Polygon = points;
        ConeGlow.UV = uv;
        ConeGlow.Visible = true;
    }
}
