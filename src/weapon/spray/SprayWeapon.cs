namespace EternalJourney.Weapon.Spray;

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

        foreach ((CpuParticles2D layer, _, float spreadRatio) in Layers)
        {
            layer.Spread = SpreadAngle * spreadRatio;
            layer.Emitting = false;
        }
        ConeParticles.Lifetime = ParticleLifetime;
        MuzzleGlow.Visible = false;
        ConeGlow.Color = GlowColor;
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
    /// 全周に広がるときの円弧の分割数
    /// </summary>
    private const int RING_SEGMENTS = 24;

    /// <summary>
    /// 全周に広がっているか
    /// </summary>
    private bool _ring;

    /// <summary>
    /// 進化「全周放射」: 粒を全方向に散らし、範囲の光を円に合わせる
    /// </summary>
    private void SpreadAllAround()
    {
        _ring = true;
        foreach ((CpuParticles2D layer, _, _) in Layers)
        {
            layer.Spread = 180f;
            layer.Amount = (int)(layer.Amount * RING_PARTICLE_RATE);
        }
        // 船の上にも重なるので、船内が見えるよう光を弱める
        ConeGlow.Color = new Color(GlowColor, GlowColor.A * RING_GLOW_RATE);
        CoreParticles.Modulate = new Color(1f, 1f, 1f, RING_GLOW_RATE);
        ConeParticles.Modulate = new Color(1f, 1f, 1f, RING_FLAME_ALPHA);
        // 光の絵は右半分の扇用なので、左半分は折り返して使う
        ConeGlow.TextureRepeat = TextureRepeatEnum.Mirror;
    }

    protected override void OnReachChanged(float reach)
    {
        if (reach < MIN_RANGE)
        {
            return;
        }
        if (!_ring && HasEvolution(Evolution.RingSpray))
        {
            SpreadAllAround();
        }
        if (_ring)
        {
            reach *= EvolutionCatalog.RING_REACH_RATE;
        }

        Vector2[] points = _ring
            ? ConeGeometry.Build(reach, ConeGeometry.FULL_CIRCLE, RING_SEGMENTS)
            : ConeGeometry.Build(reach, SpreadAngle, ArcSegments);
        ConeShape.Polygon = points;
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
        Vector2[] points = _ring
            ? ConeGeometry.Build(glowReach, ConeGeometry.FULL_CIRCLE, RING_SEGMENTS)
            : ConeGeometry.Build(glowReach, SpreadAngle * 1.15f, ArcSegments);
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
