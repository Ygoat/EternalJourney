namespace EternalJourney.Support.Common;

using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// 味方機のレーザーの見た目（機体から狙う敵までの光線。ダメージは撃つ側が与える）
/// </summary>
public partial class SupportBeam : Node2D
{
    /// <summary>
    /// 芯の太さ（px）と、にじみの太さ（px）
    /// </summary>
    private const float CORE_WIDTH = 5f;

    private const float GLOW_WIDTH = 16f;

    /// <summary>
    /// 太さが脈打つ速さ（ラジアン/秒）と幅
    /// </summary>
    private const float PULSE_SPEED = 30f;

    private const float PULSE_RANGE = 0.25f;

    private readonly Line2D _glow = new() { Width = GLOW_WIDTH };

    private readonly Line2D _core = new() { Width = CORE_WIDTH };

    private float _time;

    public SupportBeam(Color color)
    {
        TopLevel = true;
        Visible = false;
        foreach ((Line2D line, Color tint) in new[] { (_glow, new Color(color.R * 0.5f, color.G * 0.75f, color.B, 0.85f)), (_core, color.Lerp(Colors.White, 0.4f)) })
        {
            line.DefaultColor = tint;
            line.Material = PixelFx.Add;
            line.Points = new[] { Vector2.Zero, Vector2.Zero };
            AddChild(line);
        }
    }

    // エンジンがシーンを読み直すときに使う
    public SupportBeam() : this(Colors.White)
    {
    }

    /// <summary>
    /// 光線を引く（グローバル座標）
    /// </summary>
    public void Connect(Vector2 from, Vector2 to, float delta)
    {
        _time += delta;
        float pulse = 1f + (Mathf.Sin(_time * PULSE_SPEED) * PULSE_RANGE);
        _glow.Width = GLOW_WIDTH * pulse;
        foreach (Line2D line in new[] { _glow, _core })
        {
            line.SetPointPosition(0, from);
            line.SetPointPosition(1, to);
        }
        Visible = true;
    }
}
