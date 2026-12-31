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
using EternalJourney.Weapon.Base;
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

    /// <summary>
    /// 当たった敵から近くの敵へ伸びる枝の数
    /// </summary>
    [Export]
    public int BranchCount { get; set; }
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

    /// <summary>
    /// にじみがビームの外へ広がる幅の上限（px）。太いビームで甲板まで染まらないようにする
    /// </summary>
    private const float MAX_GLOW_SPREAD = 22f;

    public override void OnResolved()
    {
        base.OnResolved();

        // 見た目: 白に近い明るい芯と、ビームの色の太いにじみを重ねる
        ApplyWidth();
        Beam.DefaultColor = BeamColor.Lerp(Colors.White, 0.55f);
        Beam.Visible = false;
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

        // 最初の敵を探すレイ（最大距離まで伸ばしておく）
        Ray.TargetPosition = new Vector2(MaxReach, 0f);
        Ray.CollideWithAreas = true;
        Ray.CollideWithBodies = false;
        Ray.CollisionMask = CollisionEntity.Enemy;
        Ray.Enabled = !Piercing;
    }

    /// <summary>
    /// 研究の「多連射」で増えた射線
    /// </summary>
    private ShotLines Lines => IsPlayerOwned ? ShotLines.For(BattleRepo.Research.Value, 1) : ShotLines.None;

    protected override float LinePower => Lines.Power;

    /// <summary>
    /// 研究で太くなった分を含む、ビームの太さ（px）
    /// </summary>
    private float _width;

    /// <summary>
    /// ビームの太さを、今の研究に合わせる
    /// </summary>
    private void ApplyWidth()
    {
        float width = Thickness * Lines.Size;
        if (width == _width)
        {
            return;
        }
        _width = width;
        Beam.Width = width * 0.7f;
        BeamGlow.Width = Mathf.Min(width * 3.2f, width + MAX_GLOW_SPREAD);
    }

    protected override float GetObstructionDistance()
    {
        if (Piercing)
        {
            return float.PositiveInfinity;
        }

        // 研究とスキルの射程延長を反映した長さで探す
        Ray.TargetPosition = new Vector2(CurrentMaxReach, 0f);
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
        ApplyWidth();
        Beam.Visible = true;
        Beam.SetPointPosition(1, new Vector2(reach, 0f));
        BeamGlow.Visible = true;
        BeamGlow.SetPointPosition(1, new Vector2(reach, 0f));

        ((RectangleShape2D)BeamShape.Shape).Size = new Vector2(reach, _width);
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
        UpdateSideBeams();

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
    /// 研究の「多連射」で増えた射線の見た目と当たり判定
    /// </summary>
    private readonly List<SideBeam> _sideBeams = new();

    /// <summary>
    /// もともと枝分かれする武器の、枝の威力の割合
    /// </summary>
    private const float NATIVE_BRANCH_RATE = 0.5f;

    /// <summary>
    /// 研究に合わせて射線を増やし、それぞれを伸ばす
    /// </summary>
    private void UpdateSideBeams()
    {
        ShotLines lines = Lines;
        while (_sideBeams.Count < lines.Sides)
        {
            var beam = new SideBeam { Position = Beam.Position, Rotation = ShotLines.SideAngle(_sideBeams.Count) };
            beam.Configure(BeamColor, Piercing);
            AddChild(beam);
            _sideBeams.Add(beam);
        }
        float step = ExtendSpeed * (float)GetPhysicsProcessDeltaTime();
        foreach (SideBeam beam in _sideBeams)
        {
            beam.SetThickness(_width);
            beam.Extend(step, CurrentMaxReach);
        }
    }

    /// <summary>
    /// 射線が増えてから、ダメージを与えた回数（増えた射線は、本線より間隔をあけてダメージを与える）
    /// </summary>
    private int _ticks;

    protected override void OnDamageDealt(IReadOnlyList<Area2D> hits, float multiplier)
    {
        float atk = Atk * multiplier;
        if (_sideBeams.Count > 0 && ShotLines.FiresSides(_ticks++))
        {
            float sideRate = Lines.SideRate;
            foreach (IBaseEnemy enemy in _sideBeams.SelectMany(beam => beam.Hits()).ToArray())
            {
                enemy.TakeDamage(atk * sideRate, DamageKind.Laser, this.Source()?.Scaled(sideRate));
            }
        }
        if (hits.Count > 0)
        {
            DealBranches(hits, atk);
        }
    }

    /// <summary>
    /// 当たった敵から、近くの敵へ枝を伸ばす（もともと枝分かれする武器と、進化「分岐レーザー」）
    /// </summary>
    private void DealBranches(IReadOnlyList<Area2D> hits, float atk)
    {
        EvolutionStep step = StepOf(Evolution.BranchBeam);
        int count = BranchCount + step.Amount;
        if (count == 0)
        {
            return;
        }
        float rate = Mathf.Max(step.Rate, BranchCount > 0 ? NATIVE_BRANCH_RATE : 0f);
        Vector2 origin = hits[0].GlobalPosition;
        foreach (Area2D area in EnemyQuery.Near(GetWorld2D(), origin, EvolutionCatalog.BRANCH_RANGE, count, hits))
        {
            Vector2 to = area.GlobalPosition;
            ((IBaseEnemy)area).TakeDamage(atk * rate, DamageKind.Laser, this.Source()?.Scaled(rate));
            LightningArc.Draw(this, origin, to, BeamColor, Thickness, DamageInterval * 1.4f);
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
        foreach (SideBeam beam in _sideBeams)
        {
            beam.Retract();
        }
    }
}
