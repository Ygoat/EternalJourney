namespace EternalJourney.Ship;

using System;
using System.Collections.Generic;
using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// 船のHPが回復したことを知らせる、緑の十字の粒。船体の上に湧いて、ゆっくり昇りながら消える
/// </summary>
public partial class RepairMotes : Node2D
{
    /// <summary>
    /// 粒が消えるまでの時間（秒）
    /// </summary>
    private const float LIFETIME = 1.1f;

    /// <summary>
    /// ふくらんで現れるまでの時間（消えるまでの時間に対する割合）
    /// </summary>
    private const float GROW_RATE = 0.18f;

    /// <summary>
    /// 薄くなり始めるとき（消えるまでの時間に対する割合）
    /// </summary>
    private const float FADE_FROM = 0.55f;

    /// <summary>
    /// まとめて湧くときの、1つごとの遅れ（秒）
    /// </summary>
    private const float STAGGER = 0.04f;

    /// <summary>
    /// 同時に出す数の上限
    /// </summary>
    private const int MAX_MOTES = 40;

    private static readonly Color Edge = new(0.01f, 0.2f, 0.09f, 0.9f);

    private static readonly Color Body = new(0.2f, 1f, 0.45f);

    private static readonly Color Core = new(0.85f, 1f, 0.88f);

    private static readonly Random Random = new();

    private struct Mote
    {
        public Vector2 Position;
        public float Speed;

        /// <summary>
        /// 十字の腕の長さ（ドット）
        /// </summary>
        public int Arm;

        /// <summary>
        /// 湧いてからの時間（秒。湧く前は負）
        /// </summary>
        public float Age;
    }

    private readonly List<Mote> _motes = new();

    #region Exports
    /// <summary>
    /// 湧く範囲の、中心から縁までの大きさ（px）
    /// </summary>
    [Export]
    public Vector2 Area { get; set; } = new(120f, 140f);
    #endregion Exports

    public override void _Ready() => SetProcess(false);

    /// <summary>
    /// 粒を湧かせる
    /// </summary>
    public void Emit(int count)
    {
        for (int i = 0; i < count && _motes.Count < MAX_MOTES; i++)
        {
            _motes.Add(new Mote
            {
                Position = new Vector2(Spread() * Area.X, Spread() * Area.Y),
                Speed = 45f + (35f * Random.NextSingle()),
                Arm = Random.Next(3, 6),
                Age = -i * STAGGER,
            });
        }
        SetProcess(true);
    }

    private static float Spread() => (Random.NextSingle() * 2f) - 1f;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        for (int i = _motes.Count - 1; i >= 0; i--)
        {
            Mote mote = _motes[i];
            mote.Age += dt;
            if (mote.Age >= LIFETIME)
            {
                _motes.RemoveAt(i);
                continue;
            }
            if (mote.Age > 0f)
            {
                mote.Position.Y -= mote.Speed * dt;
            }
            _motes[i] = mote;
        }
        SetProcess(_motes.Count > 0);
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (Mote mote in _motes)
        {
            float life = mote.Age / LIFETIME;
            if (life <= 0f)
            {
                continue;
            }
            int arm = Mathf.Max(1, Mathf.RoundToInt(mote.Arm * Mathf.Min(1f, life / GROW_RATE)));
            float alpha = 1f - Mathf.Clamp((life - FADE_FROM) / (1f - FADE_FROM), 0f, 1f);
            DrawCross(mote.Position, arm + 1, 4, new Color(Edge, Edge.A * alpha));
            DrawCross(mote.Position, arm, 2, new Color(Body, alpha));
            DrawCross(mote.Position, arm - 2, 1, new Color(Core, alpha));
        }
    }

    /// <summary>
    /// ドットの格子にそろえた十字を描く
    /// </summary>
    /// <param name="center">中心</param>
    /// <param name="arm">腕の長さ（ドット）</param>
    /// <param name="half">腕の太さの半分（px）</param>
    /// <param name="color">色</param>
    private void DrawCross(Vector2 center, int arm, int half, Color color)
    {
        if (arm <= 0)
        {
            return;
        }
        Vector2 origin = PixelFx.Snap(center);
        float length = arm * PixelFx.DOT;
        float wide = half * PixelFx.DOT * 0.5f + PixelFx.DOT;
        // 重なる中央が濃くならないよう、縦の棒と、左右に出た腕に分けて描く
        DrawRect(new Rect2(origin + new Vector2(-wide, -length), new Vector2(wide * 2f, length * 2f)), color);
        if (length > wide)
        {
            DrawRect(new Rect2(origin + new Vector2(-length, -wide), new Vector2(length - wide, wide * 2f)), color);
            DrawRect(new Rect2(origin + new Vector2(wide, -wide), new Vector2(length - wide, wide * 2f)), color);
        }
    }
}
