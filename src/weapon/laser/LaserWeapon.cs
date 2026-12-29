namespace EternalJourney.Weapon.Laser;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Weapon.Continuous;
using Godot;

/// <summary>
/// レーザー武器インターフェース
/// </summary>
public interface ILaserWeapon : IContinuousWeapon;

/// <summary>
/// レーザー武器クラス（ターゲットに向けてビームを伸ばし、照射し続ける）
/// 貫通なし: 最初に当たった敵で止まり、その敵だけにダメージを与える
/// 貫通あり: 最大距離まで伸び、ビームに触れた全ての敵にダメージを与える
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class LaserWeapon : ContinuousWeapon, ILaserWeapon
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 貫通するか
    /// </summary>
    [Export]
    public bool Piercing { get; set; }

    /// <summary>
    /// レーザーの太さ（武器ローカル座標）
    /// </summary>
    [Export]
    public float Thickness { get; set; } = 6f;

    /// <summary>
    /// ビームの色
    /// </summary>
    [Export]
    public Color BeamColor { get; set; } = new Color(1f, 0.3f, 0.3f, 0.9f);
    #endregion Exports

    #region Nodes
    /// <summary>
    /// ビームの表示
    /// </summary>
    [Node]
    public Line2D Beam { get; set; } = default!;

    /// <summary>
    /// 非貫通時に最初の敵を探すレイ
    /// </summary>
    [Node]
    public RayCast2D Ray { get; set; } = default!;

    /// <summary>
    /// ビームの当たり判定形状
    /// </summary>
    [Node]
    public CollisionShape2D BeamShape { get; set; } = default!;

    /// <summary>
    /// ビームの外側の光（太く淡いにじみ）
    /// </summary>
    [Node]
    public Line2D BeamGlow { get; set; } = default!;

    /// <summary>
    /// ビームのまわりに漂う光の粒
    /// </summary>
    [Node]
    public CpuParticles2D BeamParticles { get; set; } = default!;

    /// <summary>
    /// ビームのまわりで瞬く火花
    /// </summary>
    [Node]
    public CpuParticles2D SparkleParticles { get; set; } = default!;

    /// <summary>
    /// 当たっている所から飛び散る火花
    /// </summary>
    [Node]
    public CpuParticles2D ImpactParticles { get; set; } = default!;

    /// <summary>
    /// 当たっている所の閃光
    /// </summary>
    [Node]
    public Sprite2D ImpactGlow { get; set; } = default!;

    /// <summary>
    /// 銃口の光
    /// </summary>
    [Node]
    public Sprite2D MuzzleGlow { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 直近に調べた、最初の敵までの距離（当たっていなければ無限大）
    /// </summary>
    private float _obstruction = float.PositiveInfinity;

    /// <summary>
    /// 当たった所を照らす間隔（ミリ秒）
    /// </summary>
    private const ulong FLASH_INTERVAL_MS = 150;

    private ulong _nextFlashMs;

    public override void OnResolved()
    {
        base.OnResolved();

        // 見た目: 白に近い明るい芯と、ビームの色の太いにじみを重ねる
        Beam.Width = Thickness * 0.7f;
        Beam.DefaultColor = BeamColor.Lerp(Colors.White, 0.55f);
        Beam.Visible = false;
        BeamGlow.Width = Thickness * 3.2f;
        BeamGlow.DefaultColor = new Color(BeamColor, 0.4f);
        BeamGlow.Visible = false;
        foreach (CpuParticles2D particles in new[] { BeamParticles, SparkleParticles, ImpactParticles })
        {
            particles.Color = BeamColor.Lerp(Colors.White, 0.3f);
            particles.Emitting = false;
        }
        ImpactGlow.Modulate = BeamColor.Lerp(Colors.White, 0.4f);
        ImpactGlow.Visible = false;
        MuzzleGlow.Modulate = BeamColor.Lerp(Colors.White, 0.3f);
        MuzzleGlow.Visible = false;

        // 当たり判定（共有されないよう実行時に生成する）
        BeamShape.Shape = new RectangleShape2D { Size = new Vector2(0f, Thickness) };
        DamageArea.MaxTargets = Piercing ? 0 : 1;
        DamageArea.Kind = DamageKind.Laser;
        _branchShape.Radius = EvolutionCatalog.BRANCH_RANGE;

        // 最初の敵を探すレイ（最大距離まで伸ばしておく）
        Ray.TargetPosition = new Vector2(MaxReach, 0f);
        Ray.CollideWithAreas = true;
        Ray.CollideWithBodies = false;
        Ray.CollisionMask = CollisionEntity.Enemy;
        Ray.Enabled = !Piercing;
    }

    protected override float GetObstructionDistance()
    {
        if (Piercing)
        {
            return float.PositiveInfinity;
        }

        // 研究の射程延長を反映した長さで探す
        Ray.TargetPosition = new Vector2(MaxReach * BattleRepo.Research.Value.ReachMultiplier, 0f);
        Ray.ForceRaycastUpdate();
        if (!Ray.IsColliding())
        {
            _obstruction = float.PositiveInfinity;
            return _obstruction;
        }

        // ワールド距離を武器ローカル座標に直す
        _obstruction = Ray.GlobalPosition.DistanceTo(Ray.GetCollisionPoint()) / GlobalScale.X;
        return _obstruction;
    }

    protected override void OnReachChanged(float reach)
    {
        Beam.Visible = true;
        Beam.SetPointPosition(1, new Vector2(reach, 0f));
        BeamGlow.Visible = true;
        BeamGlow.SetPointPosition(1, new Vector2(reach, 0f));

        ((RectangleShape2D)BeamShape.Shape).Size = new Vector2(reach, Thickness);
        BeamShape.Position = new Vector2(reach / 2f, 0f);

        // 光の粒はビームの長さ全体から湧き出させる
        Vector2 center = Beam.Position + new Vector2(reach / 2f, 0f);
        Vector2 extents = new(Mathf.Max(1f, reach / 2f), Thickness * 0.5f);
        foreach (CpuParticles2D particles in new[] { BeamParticles, SparkleParticles })
        {
            particles.Position = center;
            particles.EmissionRectExtents = extents;
            particles.Emitting = true;
        }
        MuzzleGlow.Visible = true;

        // 敵に届いているときだけ、当たっている所に火花と閃光を出す
        bool hitting = !Piercing && reach >= _obstruction - 2f;
        Vector2 end = Beam.Position + new Vector2(reach, 0f);
        ImpactParticles.Position = end;
        ImpactParticles.Emitting = hitting;
        ImpactGlow.Position = end;
        ImpactGlow.Visible = hitting;

        // 当たっている敵を、一定の間隔でビームの色に照らす
        ulong now = Time.GetTicksMsec();
        if (hitting && now >= _nextFlashMs)
        {
            _nextFlashMs = now + FLASH_INTERVAL_MS;
            FlashLights.Flash(this, ImpactGlow.GlobalPosition, BeamColor, 60f, 1.1f, 0.2f);
        }
    }

    /// <summary>
    /// 枝の折れ線の、途中の点の数
    /// </summary>
    private const int BRANCH_SEGMENTS = 5;

    /// <summary>
    /// 枝の折れ線が左右に振れる幅（px）
    /// </summary>
    private const float BRANCH_JITTER = 9f;

    private readonly CircleShape2D _branchShape = new();

    /// <summary>
    /// 進化「分岐レーザー」: 当たった敵から、近くの敵へ枝を伸ばす
    /// </summary>
    protected override void OnDamageDealt(IReadOnlyList<Area2D> hits, float multiplier)
    {
        if (hits.Count == 0 || !HasEvolution(Evolution.BranchBeam))
        {
            return;
        }
        Vector2 origin = hits[0].GlobalPosition;
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = _branchShape,
            Transform = new Transform2D(0f, origin),
            CollideWithAreas = true,
            CollideWithBodies = false,
            CollisionMask = CollisionEntity.Enemy,
        };
        Area2D[] others = GetWorld2D().DirectSpaceState.IntersectShape(query, 32)
            .Select(hit => hit["collider"].AsGodotObject())
            .OfType<Area2D>()
            .Where(area => area is IBaseEnemy && !hits.Contains(area))
            .ToArray();
        IReadOnlyList<int> targets = BranchTargets.Pick(
            origin, others.Select(area => area.GlobalPosition).ToArray(), EvolutionCatalog.BRANCH_RANGE, EvolutionCatalog.BRANCH_COUNT);
        foreach (int target in targets)
        {
            Area2D area = others[target];
            ((IBaseEnemy)area).TakeDamage(Atk * multiplier * EvolutionCatalog.BRANCH_DAMAGE_RATE, DamageKind.Laser);
            DrawBranch(origin, area.GlobalPosition);
        }
    }

    /// <summary>
    /// 枝を稲妻のような折れ線で描き、すぐに消す
    /// </summary>
    private void DrawBranch(Vector2 from, Vector2 to)
    {
        Vector2 side = from.DirectionTo(to).Orthogonal();
        var points = new Vector2[BRANCH_SEGMENTS + 1];
        for (int i = 0; i <= BRANCH_SEGMENTS; i++)
        {
            bool end = i is 0 or BRANCH_SEGMENTS;
            float jitter = end ? 0f : (float)GD.RandRange(-BRANCH_JITTER, BRANCH_JITTER);
            points[i] = from.Lerp(to, i / (float)BRANCH_SEGMENTS) + side * jitter;
        }
        // 太く淡いにじみと、白に近い芯を重ねる
        foreach ((float width, Color color) in new[]
        {
            (Thickness * 2f, new Color(BeamColor, 0.4f)),
            (Thickness * 0.6f, BeamColor.Lerp(Colors.White, 0.6f)),
        })
        {
            var line = new Line2D { Points = points, Width = width, DefaultColor = color, Material = PixelFx.Add, TopLevel = true, ZIndex = 1 };
            AddChild(line);
            Tween tween = line.CreateTween();
            tween.TweenProperty(line, "modulate:a", 0f, DamageInterval * 1.4f);
            tween.TweenCallback(Callable.From(line.QueueFree));
        }
    }

    protected override void OnChannelEnded()
    {
        Beam.Visible = false;
        BeamGlow.Visible = false;
        BeamParticles.Emitting = false;
        SparkleParticles.Emitting = false;
        ImpactParticles.Emitting = false;
        ImpactGlow.Visible = false;
        MuzzleGlow.Visible = false;
    }
}
