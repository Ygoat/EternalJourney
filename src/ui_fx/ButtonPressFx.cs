namespace EternalJourney.UiFx;

using System;
using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// ボタンを押したときの光の演出（ボタンの子として重ねて描き、終わったら自分で片付く）。
/// ボタン全体の閃光・押した位置から広がる波紋・飛び散る光の粒・（決定ボタンは）外へ広がる枠
/// </summary>
public partial class ButtonPressFx : Control
{
    /// <summary>
    /// 加算合成（光って見えるようにする）。全インスタンスで共有する
    /// </summary>
    private static CanvasItemMaterial? _additive;

    private static readonly Random Random = new();

    private const float DURATION = 0.42f;
    private const float FLASH_TIME = 0.16f;
    private const int SPARK_COUNT = 9;

    /// <summary>
    /// 絵の枠を使うボタンの、斜めに落とした角の大きさ（px）
    /// </summary>
    private const int TEXTURE_CORNER = 10;

    private Vector2 _origin;
    private Color _color;
    private bool _strong;
    private float _age;
    private StyleBoxFlat? _shape;
    private StyleBoxFlat? _outline;
    private readonly (Vector2 Direction, float Speed)[] _sparks = new (Vector2, float)[SPARK_COUNT];

    /// <summary>
    /// ボタンに演出を重ねる
    /// </summary>
    /// <param name="button">押されたボタン</param>
    /// <param name="localPoint">押した位置（ボタン内の座標）</param>
    /// <param name="color">光の色</param>
    /// <param name="strong">決定ボタンなど、強めに光らせるか</param>
    public static void Play(Control button, Vector2 localPoint, Color color, bool strong)
    {
        _additive ??= new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        var fx = new ButtonPressFx
        {
            MouseFilter = MouseFilterEnum.Ignore,
            ProcessMode = ProcessModeEnum.Always,
            Material = _additive,
            _origin = localPoint,
            _color = color,
            _strong = strong,
            _shape = ShapeOf(button),
        };
        fx._outline = (StyleBoxFlat)fx._shape.Duplicate();
        fx._outline.DrawCenter = false;
        for (int i = 0; i < SPARK_COUNT; i++)
        {
            float angle = (i + (float)Random.NextDouble() * 0.6f) * Mathf.Tau / SPARK_COUNT;
            fx._sparks[i] = (Vector2.FromAngle(angle), 0.6f + 0.6f * (float)Random.NextDouble());
        }
        button.AddChild(fx);
        fx.SetAnchorsPreset(LayoutPreset.FullRect);
        fx.SetOffsetsPreset(LayoutPreset.FullRect);
    }

    /// <summary>
    /// 閃光をボタンの形（角の落とし方）に合わせるための箱
    /// </summary>
    private static StyleBoxFlat ShapeOf(Control button)
    {
        var shape = new StyleBoxFlat();
        if (button.GetThemeStylebox("normal") is StyleBoxFlat normal)
        {
            shape.CornerRadiusTopLeft = normal.CornerRadiusTopLeft;
            shape.CornerRadiusTopRight = normal.CornerRadiusTopRight;
            shape.CornerRadiusBottomLeft = normal.CornerRadiusBottomLeft;
            shape.CornerRadiusBottomRight = normal.CornerRadiusBottomRight;
        }
        else
        {
            // 絵の枠は角を斜めに落としているので、閃光も同じ形にする
            shape.SetCornerRadiusAll(TEXTURE_CORNER);
            shape.CornerDetail = 1;
            shape.AntiAliasing = false;
        }
        return shape;
    }

    public override void _Process(double delta)
    {
        _age += (float)delta;
        if (_age >= DURATION)
        {
            QueueFree();
            return;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        Vector2 size = Size;
        float t = _age / DURATION;
        float fade = 1f - t;

        // ボタン全体が一瞬明るくなる
        if (_age < FLASH_TIME && _shape != null)
        {
            float f = 1f - _age / FLASH_TIME;
            _shape.BgColor = new Color(_color, (_strong ? 0.45f : 0.3f) * f * f);
            DrawStyleBox(_shape, new Rect2(Vector2.Zero, size));
        }

        // 押した位置から広がる波紋（2重）
        float reach = Mathf.Max(size.X, size.Y) * (_strong ? 0.85f : 0.6f);
        float ease = 1f - Mathf.Pow(1f - t, 3f);
        PixelFx.DrawRing(this, _origin, Mathf.Max(1f, reach * ease), fade > 0.5f ? 2 : 1, new Color(_color, 0.8f * fade));
        float t2 = Mathf.Clamp((_age - 0.07f) / DURATION, 0f, 1f);
        if (t2 > 0f)
        {
            float ease2 = 1f - Mathf.Pow(1f - t2, 3f);
            PixelFx.DrawRing(this, _origin, Mathf.Max(1f, reach * 0.65f * ease2), 1, new Color(1f, 1f, 1f, 0.5f * (1f - t2)));
        }
        PixelFx.DrawDisc(this, _origin, 10f * fade, new Color(1f, 1f, 1f, 0.6f * fade * fade));

        // 光の粒が飛び散る
        float distance = reach * 0.55f * ease;
        foreach ((Vector2 direction, float speed) in _sparks)
        {
            // 先頭ほど大きく濃いドットを並べて尾を引かせる
            for (int i = 0; i < 4; i++)
            {
                float back = 1f - 0.12f * i;
                PixelFx.DrawDot(this, _origin + direction * distance * speed * back, i == 0 ? 2 : 1, new Color(_color, fade * back));
            }
        }

        // 決定ボタンは枠が外へ広がる
        if (_strong && _outline != null)
        {
            float grow = 14f * ease;
            _outline.BorderColor = new Color(_color, 0.9f * fade);
            _outline.SetBorderWidthAll(Mathf.Max(1, Mathf.RoundToInt(3f * fade)));
            DrawStyleBox(_outline, new Rect2(new Vector2(-grow, -grow), size + new Vector2(grow, grow) * 2f));
        }
    }
}
