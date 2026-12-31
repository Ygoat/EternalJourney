namespace EternalJourney.Support.Common;

using System.Collections.Generic;
using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// 味方機の機体（僚機・防衛機・護衛機で共通。右向き。差し色だけを変える）
/// </summary>
public partial class DroneBody : Node2D
{
    /// <summary>
    /// 機体の絵（1文字が1ドット。D: 輪郭、G: 影、W: 明るい面、A: 差し色、E: 噴射口）
    /// </summary>
    private static readonly string[] _pixels =
    {
        "..DDD......",
        "..DWWD.....",
        "E.DGWWDD...",
        "EADGGWWWDD.",
        ".ADAAAWWWWD",
        "EADGGWWWDD.",
        "E.DGWWDD...",
        "..DWWD.....",
        "..DDD......",
    };

    /// <summary>
    /// 差し色
    /// </summary>
    public Color Accent { get; set; } = new(0.4f, 0.85f, 1f);

    private Dictionary<char, Color> Palette => new()
    {
        ['D'] = new Color(0.1f, 0.13f, 0.2f),
        ['G'] = new Color(0.45f, 0.52f, 0.62f),
        ['W'] = new Color(0.85f, 0.9f, 0.96f),
        ['A'] = Accent,
        ['E'] = Accent.Lerp(Colors.White, 0.5f),
    };

    public override void _Draw()
    {
        Dictionary<char, Color> palette = Palette;
        Vector2 origin = new Vector2(-_pixels[0].Length, -_pixels.Length) * PixelFx.DOT / 2f;
        for (int y = 0; y < _pixels.Length; y++)
        {
            for (int x = 0; x < _pixels[y].Length; x++)
            {
                if (palette.TryGetValue(_pixels[y][x], out Color color))
                {
                    DrawRect(new Rect2(origin + (new Vector2(x, y) * PixelFx.DOT), Vector2.One * PixelFx.DOT), color);
                }
            }
        }
    }
}
