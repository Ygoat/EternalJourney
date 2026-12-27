namespace EternalJourney.Common.Effects;

using System;
using Godot;

/// <summary>
/// 火花の飛び散り（命中・撃破・回収などの小さな演出）。
/// 1つのノードで複数の火花を線として描き、消えたら自分で片付く
/// </summary>
public partial class SparkBurst : Node2D
{
    /// <summary>
    /// 加算合成（光って見えるようにする）。全インスタンスで共有する
    /// </summary>
    private static CanvasItemMaterial? _additive;

    private static readonly Random Random = new();

    private struct Spark
    {
        public Vector2 Position;
        public Vector2 Velocity;
        public float Length;
    }

    private Spark[] _sparks = Array.Empty<Spark>();
    private Color _color = Colors.White;
    private float _lifetime = 0.3f;
    private float _width = 2f;
    private float _drag = 4f;
    private float _flashRadius;
    private float _age;

    /// <summary>
    /// 発生点の閃光が消えるまでの時間（秒）
    /// </summary>
    private const float FLASH_TIME = 0.08f;

    /// <summary>
    /// 1つの火花の尾のドット数の上限
    /// </summary>
    private const int MAX_TAIL_DOTS = 6;

    /// <summary>
    /// 火花を飛ばす
    /// </summary>
    /// <param name="parent">追加先（ワールドの座標で描く）</param>
    /// <param name="globalPosition">発生位置</param>
    /// <param name="color">色</param>
    /// <param name="count">火花の数</param>
    /// <param name="speed">初速（px/秒）</param>
    /// <param name="lifetime">消えるまでの時間（秒）</param>
    /// <param name="direction">飛ぶ向き（ゼロなら全方向）</param>
    /// <param name="spreadDeg">向きのばらつき（度）</param>
    /// <param name="width">線の太さ</param>
    /// <param name="flashRadius">発生点に一瞬光る円の半径（0 なら光らない）</param>
    public static SparkBurst Spawn(
        Node parent,
        Vector2 globalPosition,
        Color color,
        int count = 6,
        float speed = 180f,
        float lifetime = 0.25f,
        Vector2 direction = default,
        float spreadDeg = 360f,
        float width = 2f,
        float flashRadius = 0f)
    {
        _additive ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        var burst = new SparkBurst
        {
            TopLevel = true,
            Material = _additive,
            ZIndex = 5,
            _color = color,
            _lifetime = Math.Max(0.05f, lifetime),
            _width = width,
            _flashRadius = flashRadius,
            _sparks = new Spark[Math.Max(1, count)],
        };
        float baseAngle = direction == Vector2.Zero ? 0f : direction.Angle();
        float spread = Mathf.DegToRad(direction == Vector2.Zero ? 360f : spreadDeg);
        for (int i = 0; i < burst._sparks.Length; i++)
        {
            float angle = baseAngle + ((float)Random.NextDouble() - 0.5f) * spread;
            float v = speed * (0.45f + 0.55f * (float)Random.NextDouble());
            burst._sparks[i] = new Spark
            {
                Position = Vector2.Zero,
                Velocity = Vector2.FromAngle(angle) * v,
                Length = 0.035f + 0.04f * (float)Random.NextDouble(),
            };
        }
        parent.AddChild(burst);
        burst.GlobalPosition = PixelFx.Snap(globalPosition);
        return burst;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _age += dt;
        if (_age >= _lifetime)
        {
            QueueFree();
            return;
        }
        // 空気抵抗のように減速させ、勢いよく散ってすっと止まる見た目にする
        float damp = Mathf.Exp(-_drag * dt);
        for (int i = 0; i < _sparks.Length; i++)
        {
            _sparks[i].Position += _sparks[i].Velocity * dt;
            _sparks[i].Velocity *= damp;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        float life = 1f - _age / _lifetime;
        Color head = new(_color.R, _color.G, _color.B, _color.A * life);
        Color core = new(1f, 1f, 1f, 0.8f * life * life);
        if (_flashRadius > 0f && _age < FLASH_TIME)
        {
            float f = 1f - _age / FLASH_TIME;
            PixelFx.DrawDisc(this, Vector2.Zero, _flashRadius * (1.4f - 0.4f * f), new Color(_color.R, _color.G, _color.B, 0.5f * f));
            PixelFx.DrawDisc(this, Vector2.Zero, _flashRadius * 0.55f * f, new Color(1f, 1f, 1f, 0.9f * f));
        }
        foreach (Spark spark in _sparks)
        {
            // 速度の向きに尾を引くドットの列（速いほど長い）
            Vector2 tail = -spark.Velocity * spark.Length;
            int steps = Mathf.Clamp(Mathf.CeilToInt(tail.Length() / (PixelFx.DOT * 1.5f)), 1, MAX_TAIL_DOTS);
            for (int i = steps; i > 0; i--)
            {
                float t = i / (float)steps;
                PixelFx.DrawDot(this, spark.Position + tail * t, 1, new Color(head, head.A * (1f - 0.7f * t)));
            }
            PixelFx.DrawDot(this, spark.Position, _width >= 3f && life > 0.4f ? 2 : 1, head);
            PixelFx.DrawDot(this, spark.Position, 1, core);
        }
    }
}
