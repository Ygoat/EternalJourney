namespace EternalJourney.StarField;

using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// 宇宙の背景（黒地に星が上から下へ流れる）
/// 星は3つの層に分かれ、手前の層ほど大きく明るく、速く流れる（遠近感の演出だけで、ゲームの状態は持たない）
/// </summary>
public partial class StarField : Control
{
    /// <summary>
    /// 層ごとの星の数（奥 → 手前）
    /// </summary>
    [Export]
    public int[] StarCounts { get; set; } = { 70, 40, 18 };

    /// <summary>
    /// 層ごとの流れる速さ（px/秒、奥 → 手前）
    /// </summary>
    [Export]
    public float[] Speeds { get; set; } = { 18f, 55f, 140f };

    /// <summary>
    /// 層ごとの星の大きさ（半径 px、奥 → 手前）
    /// </summary>
    [Export]
    public float[] Sizes { get; set; } = { 1.0f, 1.8f, 2.8f };

    /// <summary>
    /// 層ごとの明るさ（奥 → 手前）
    /// </summary>
    [Export]
    public float[] Brightness { get; set; } = { 0.4f, 0.7f, 1.0f };

    /// <summary>
    /// 背景色
    /// </summary>
    [Export]
    public Color BackgroundColor { get; set; } = Colors.Black;

    /// <summary>
    /// 手前の層の星を縦に伸ばす長さ（速さに比例。流れている感じを出す）
    /// </summary>
    [Export]
    public float StreakFactor { get; set; } = 0.04f;

    private readonly Random _random = new();
    private readonly List<Star>[] _layers = { new(), new(), new() };

    /// <summary>
    /// 星1つ分（位置と色味）
    /// </summary>
    private struct Star
    {
        public Vector2 Position;
        public Color Color;
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Vector2 size = Size == Vector2.Zero ? new Vector2(720f, 1280f) : Size;
        for (int layer = 0; layer < _layers.Length; layer++)
        {
            for (int i = 0; i < StarCounts[layer]; i++)
            {
                _layers[layer].Add(new Star
                {
                    Position = new Vector2((float)_random.NextDouble() * size.X, (float)_random.NextDouble() * size.Y),
                    Color = StarColor(Brightness[layer]),
                });
            }
        }
    }

    public override void _Process(double delta)
    {
        Vector2 size = Size;
        for (int layer = 0; layer < _layers.Length; layer++)
        {
            List<Star> stars = _layers[layer];
            float move = Speeds[layer] * (float)delta;
            for (int i = 0; i < stars.Count; i++)
            {
                Star star = stars[i];
                star.Position.Y += move;
                // 下に抜けたら、上の端の別の位置から入り直す
                if (star.Position.Y > size.Y + 8f)
                {
                    star.Position = new Vector2((float)_random.NextDouble() * size.X, -8f);
                }
                stars[i] = star;
            }
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), BackgroundColor);
        for (int layer = 0; layer < _layers.Length; layer++)
        {
            float radius = Sizes[layer];
            float streak = Speeds[layer] * StreakFactor;
            foreach (Star star in _layers[layer])
            {
                if (streak > radius)
                {
                    // 速い層は縦長の光の筋にする
                    DrawLine(star.Position - new Vector2(0f, streak), star.Position, star.Color * new Color(1, 1, 1, 0.5f), radius);
                }
                DrawCircle(star.Position, radius, star.Color);
            }
        }
    }

    /// <summary>
    /// 星の色（白を基本に、わずかに青や黄みを混ぜる）
    /// </summary>
    private Color StarColor(float brightness)
    {
        float tint = (float)_random.NextDouble();
        Color baseColor = tint < 0.15f ? new Color(0.75f, 0.85f, 1f)
            : tint < 0.25f ? new Color(1f, 0.92f, 0.75f)
            : Colors.White;
        float b = brightness * (0.75f + 0.25f * (float)_random.NextDouble());
        return new Color(baseColor.R * b, baseColor.G * b, baseColor.B * b, 1f);
    }
}
