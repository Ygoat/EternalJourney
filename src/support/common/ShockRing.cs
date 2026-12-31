namespace EternalJourney.Support.Common;

using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// 広がって消える、ドットの輪
/// </summary>
public partial class ShockRing : Node2D
{
    private float _radius;
    private Color _color;

    /// <summary>
    /// 輪を1つ広げる
    /// </summary>
    public static void Spawn(Node parent, Vector2 center, float radius, Color color, float duration)
    {
        var ring = new ShockRing { TopLevel = true, Position = center, Material = PixelFx.Add };
        parent.AddChild(ring);
        Tween tween = ring.CreateTween();
        tween.TweenMethod(Callable.From<float>(rate => ring.Show(radius * rate, new Color(color, 1f - (rate * rate)))), 0.15f, 1f, duration)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenCallback(Callable.From(ring.QueueFree));
    }

    private void Show(float radius, Color color)
    {
        _radius = radius;
        _color = color;
        QueueRedraw();
    }

    public override void _Draw()
    {
        PixelFx.DrawRing(this, Vector2.Zero, _radius, 3, _color);
        PixelFx.DrawRing(this, Vector2.Zero, _radius * 0.9f, 1, new Color(_color, _color.A * 0.6f));
    }
}
