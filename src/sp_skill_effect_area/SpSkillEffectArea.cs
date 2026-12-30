namespace EternalJourney.SpSkillEffectArea;

using System;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Enemy.Base;
using EternalJourney.Game.Domain;
using EternalJourney.SpSkillEffectArea.State;
using Godot;

/// <summary>
/// SPスキル効果範囲インターフェース
/// </summary>
public interface ISpSkillEffectArea : IArea2D
{
}

/// <summary>
/// SPスキル効果範囲クラス（衝撃波の表示と命中処理のみ。効果の内容は SpSkillLogic が決める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SpSkillEffectArea : Area2D, ISpSkillEffectArea
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    /// <summary>
    /// SPスキルロジック
    /// </summary>
    public ISpSkillLogic SpSkillLogic { get; set; } = default!;

    /// <summary>
    /// SPスキルロジックバインド
    /// </summary>
    public LogicBlock.Binding SpSkillBinding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 衝撃波の開始半径
    /// </summary>
    [Export]
    public float StartRadius { get; set; } = 10f;

    /// <summary>
    /// 衝撃波の最大半径
    /// </summary>
    [Export]
    public float MaxRadius { get; set; } = 1000f;

    /// <summary>
    /// 衝撃波が最大半径に達するまでの時間（秒）
    /// </summary>
    [Export]
    public float ExpandDuration { get; set; } = 1f;

    /// <summary>
    /// 衝撃波の輪の絵（512px）
    /// </summary>
    [Export]
    public Texture2D? RingTexture { get; set; }
    #endregion Exports

    #region Nodes
    [Node]
    public CollisionShape2D CollisionShape2D { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    [Dependency]
    public IGameRepo GameRepo => this.DependOn<IGameRepo>();
    #endregion Dependencies

    /// <summary>
    /// 降り注ぐ爆発が、狙った敵からずれる距離（px）
    /// </summary>
    private const float BLAST_SCATTER = 45f;

    /// <summary>
    /// 敵がいないときに爆発を落とす範囲（船からの距離、px）
    /// </summary>
    private const float BLAST_AREA = 420f;

    /// <summary>
    /// 狙う敵を選ぶときに調べる数
    /// </summary>
    private const int BLAST_CANDIDATES = 24;

    public void Setup()
    {
        // コリジョンレイヤをプレイヤー弾に、マスクを敵に設定
        CollisionLayer = CollisionEntity.PlayerBullet;
        CollisionMask = CollisionEntity.Enemy;
        // 衝撃波が出ていない間は判定しない
        Monitoring = false;
        SetProcess(false);
        SpSkillLogic = new SpSkillLogic();
        SpSkillBinding = SpSkillLogic.Bind();
    }

    public void OnResolved()
    {
        SpSkillLogic.Set(BattleRepo);
        SpSkillLogic.Set(GameRepo);
        SpSkillBinding
            .OnOutput((in SpSkillLogic.Output.Burst _) => Burst())
            .OnOutput((in SpSkillLogic.Output.ShowWave output) => ShowWave(ToneColor(output.Tone)))
            .OnOutput((in SpSkillLogic.Output.AimBlast _) => AimBlast())
            .OnOutput((in SpSkillLogic.Output.ProcessingChanged output) => SetProcess(output.Enabled));
        AreaEntered += OnAreaEntered;
        SpSkillLogic.Start<SpSkillState.Ready>();
    }

    public void OnProcess(double delta) => SpSkillLogic.Input(new SpSkillLogic.Input.Process(delta));

    /// <summary>
    /// 衝撃波を広げる
    /// </summary>
    private void Burst()
    {
        var shape = (CircleShape2D)CollisionShape2D.Shape;
        shape.Radius = StartRadius;
        SetDeferred(Area2D.PropertyName.Monitoring, true);
        Tween tween = CreateTween();
        tween.TweenProperty(shape, "radius", MaxRadius, ExpandDuration);
        tween.TweenCallback(Callable.From(() =>
        {
            shape.Radius = StartRadius;
            SetDeferred(Area2D.PropertyName.Monitoring, false);
        }));
    }

    /// <summary>
    /// 輪の絵の半径（px）
    /// </summary>
    private const float RING_TEXTURE_RADIUS = 256f;

    /// <summary>
    /// 2つ目の輪が追いかけるまでの時間（秒）
    /// </summary>
    private const float ECHO_DELAY = 0.12f;

    /// <summary>
    /// 衝撃波の色
    /// </summary>
    private static Color ToneColor(SpTone tone) => tone switch
    {
        SpTone.Fire => new Color(1f, 0.55f, 0.25f),
        SpTone.Poison => new Color(0.45f, 1f, 0.4f),
        SpTone.Hack => new Color(0.75f, 0.5f, 1f),
        SpTone.Spark => new Color(1f, 0.95f, 0.45f),
        SpTone.Blood => new Color(1f, 0.35f, 0.45f),
        SpTone.Power => new Color(1f, 0.82f, 0.35f),
        SpTone.Ice => new Color(0.6f, 0.9f, 1f),
        _ => Colors.White,
    };

    /// <summary>
    /// 衝撃波の輪を2つ、少しずらして広げる
    /// </summary>
    private void ShowWave(Color color)
    {
        FlashLights.Flash(this, GlobalPosition, color, 420f, 1.6f, 0.45f);
        SpawnRing(color, 0f);
        SpawnRing(new Color(color, 0.7f), ECHO_DELAY);
    }

    private void SpawnRing(Color color, float delay)
    {
        var ring = new Sprite2D
        {
            Texture = RingTexture,
            Material = PixelFx.Add,
            Scale = Vector2.One * (StartRadius / RING_TEXTURE_RADIUS),
            Modulate = color,
        };
        AddChild(ring);
        // 当たり判定と同じ速さで広げる
        Tween tween = ring.CreateTween().SetParallel();
        tween.TweenProperty(ring, "scale", Vector2.One * (MaxRadius / RING_TEXTURE_RADIUS), ExpandDuration).SetDelay(delay);
        tween.TweenProperty(ring, "modulate:a", 0f, ExpandDuration).SetDelay(delay).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
        tween.Chain().TweenCallback(Callable.From(ring.QueueFree));
    }

    /// <summary>
    /// 画面にいる敵からランダムに1体を選び、少しずらして爆発を落とす。敵がいなければ船のまわりに落とす
    /// </summary>
    private void AimBlast()
    {
        Rect2 screen = GetViewportRect();
        Area2D[] targets = EnemyQuery.Near(GetWorld2D(), GlobalPosition, MaxRadius, BLAST_CANDIDATES)
            .Where(area => screen.HasPoint(area.GlobalPosition))
            .ToArray();
        float reach = targets.Length > 0 ? BLAST_SCATTER : BLAST_AREA;
        Vector2 center = targets.Length > 0 ? targets[(int)(GD.Randi() % targets.Length)].GlobalPosition : GlobalPosition;
        Vector2 offset = Vector2.FromAngle((float)GD.RandRange(0.0, Mathf.Tau)) * reach * (float)GD.Randf();
        SpSkillLogic.Input(new SpSkillLogic.Input.BlastAimed(center + offset));
    }

    private void OnAreaEntered(Area2D area)
    {
        if (area is IBaseEnemy enemy)
        {
            SpSkillLogic.Input(new SpSkillLogic.Input.EnemyTouched(enemy));
        }
    }

    public void OnExitTree()
    {
        AreaEntered -= OnAreaEntered;
        SpSkillBinding.Dispose();
        ((IDisposable)SpSkillLogic).Dispose();
    }
}
