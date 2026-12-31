namespace EternalJourney.Support.Common;

using EternalJourney.Common.Effects;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using Godot;

/// <summary>
/// 援護と護衛機が撃つ小さな弾。敵を追いかけ、最初に触れた敵1体に当たって消える
/// </summary>
public partial class SupportShot : Area2D
{
    /// <summary>
    /// 狙う敵がいなくなったときに、次を探す距離（px）
    /// </summary>
    private const float SEARCH_RANGE = 420f;

    /// <summary>
    /// 飛んでいられる時間（秒）
    /// </summary>
    private const float LIFE = 2.2f;

    private const float HIT_RADIUS = 9f;

    /// <summary>
    /// 尾の長さ（px）
    /// </summary>
    private const float TAIL = 18f;

    private static readonly CircleShape2D _shape = new() { Radius = HIT_RADIUS };

    /// <summary>
    /// 弾の設定
    /// </summary>
    /// <param name="Damage">威力</param>
    /// <param name="Kind">ダメージの種類</param>
    /// <param name="Speed">速さ（px/秒）</param>
    /// <param name="TurnRate">1秒に曲がれる角度（度）</param>
    /// <param name="Color">色</param>
    /// <param name="Dots">弾の大きさ（ドット）</param>
    public readonly record struct Config(float Damage, DamageKind Kind, float Speed, float TurnRate, Color Color, int Dots = 3);

    private Config _config;
    private Area2D? _target;
    private float _life = LIFE;

    /// <summary>
    /// 弾を撃つ
    /// </summary>
    /// <param name="parent">置く先（撃った機体より長生きする親）</param>
    /// <param name="from">撃つ位置</param>
    /// <param name="angle">最初の向き（ラジアン）</param>
    /// <param name="target">狙う敵（いなければ null）</param>
    /// <param name="config">弾の設定</param>
    public static void Fire(Node parent, Vector2 from, float angle, Area2D? target, Config config)
    {
        var shot = new SupportShot { _config = config, _target = target, TopLevel = true, Rotation = angle, Position = from };
        parent.AddChild(shot);
    }

    public override void _Ready()
    {
        CollisionLayer = 0;
        CollisionMask = CollisionEntity.Enemy;
        AddChild(new CollisionShape2D { Shape = _shape });
        Material = PixelFx.Add;
        AreaEntered += OnAreaEntered;
    }

    public override void _Draw()
    {
        Color color = _config.Color;
        for (float back = PixelFx.DOT; back < TAIL; back += PixelFx.DOT)
        {
            PixelFx.DrawDot(this, new Vector2(-back, 0f), 1, new Color(color, 0.6f * (1f - (back / TAIL))));
        }
        PixelFx.DrawDot(this, Vector2.Zero, _config.Dots + 2, new Color(color, 0.35f));
        PixelFx.DrawDot(this, Vector2.Zero, _config.Dots, color.Lerp(Colors.White, 0.6f));
    }

    public override void _PhysicsProcess(double delta)
    {
        _life -= (float)delta;
        if (_life <= 0f)
        {
            QueueFree();
            return;
        }
        // 倒れた敵はプールへ戻ってツリーから外れる
        if (_target == null || !IsInstanceValid(_target) || !_target.IsInsideTree())
        {
            _target = EnemyQuery.Near(GetWorld2D(), GlobalPosition, SEARCH_RANGE, 1) is [var found, ..] ? found : null;
        }
        if (_target != null)
        {
            float wanted = GlobalPosition.AngleToPoint(_target.GlobalPosition);
            Rotation = Mathf.RotateToward(Rotation, wanted, Mathf.DegToRad(_config.TurnRate) * (float)delta);
        }
        Position += Vector2.FromAngle(Rotation) * _config.Speed * (float)delta;
    }

    private void OnAreaEntered(Area2D area)
    {
        if (area is not IBaseEnemy enemy || IsQueuedForDeletion())
        {
            return;
        }
        QueueFree();
        enemy.TakeDamage(_config.Damage, _config.Kind);
        SparkBurst.Spawn(GetViewport(), GlobalPosition, _config.Color, count: 4, speed: 180f, lifetime: 0.2f,
            direction: Vector2.FromAngle(Rotation + Mathf.Pi), spreadDeg: 140f);
    }
}
