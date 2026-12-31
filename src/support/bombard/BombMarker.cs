namespace EternalJourney.Support.Bombard;

using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// 爆弾の落ちる場所の印と、落ちてくる爆弾
/// </summary>
public partial class BombMarker : Node2D
{
    /// <summary>
    /// 落ち始める高さ（px）
    /// </summary>
    private const float HEIGHT = 220f;

    private float _fall;

    /// <summary>
    /// 爆発の半径（px）
    /// </summary>
    public float Radius { get; set; }

    /// <summary>
    /// 落ち具合（1 で着弾）
    /// </summary>
    public float Fall
    {
        get => _fall;
        set
        {
            _fall = value;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        PixelFx.DrawRing(this, Vector2.Zero, Mathf.Lerp(Radius, Radius * 0.35f, Fall), 1, new Color(1f, 0.55f, 0.25f, 0.8f));
        var bomb = new Vector2(0f, -HEIGHT * (1f - Fall));
        PixelFx.DrawDot(this, bomb, 7, new Color(0.15f, 0.13f, 0.2f));
        PixelFx.DrawDot(this, bomb + new Vector2(-2f, -2f), 3, new Color(1f, 0.75f, 0.4f));
    }
}
