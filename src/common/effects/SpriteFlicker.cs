namespace EternalJourney.Common.Effects;

using System;
using Godot;

/// <summary>
/// 親の CanvasItem（スプライトなど）を明滅・揺らぎ・回転させる表示部品（ゲームの状態は持たない）
/// 明るさは SelfModulate を使うので、Modulate を使うフェードの Tween とは干渉しない
/// </summary>
public partial class SpriteFlicker : Node
{
    /// <summary>
    /// 明滅の速さ（回/秒）
    /// </summary>
    [Export]
    public float Speed { get; set; } = 18f;

    /// <summary>
    /// 一番暗いときの明るさ
    /// </summary>
    [Export]
    public float BrightnessMin { get; set; } = 0.75f;

    /// <summary>
    /// 一番明るいときの明るさ（1 を超えると元の色より明るくなる）
    /// </summary>
    [Export]
    public float BrightnessMax { get; set; } = 1.3f;

    /// <summary>
    /// 大きさの揺れ幅（割合。0 で揺らさない）
    /// </summary>
    [Export]
    public float ScaleJitter { get; set; } = 0.08f;

    /// <summary>
    /// 回転の速さ（ラジアン/秒。0 で回さない）
    /// </summary>
    [Export]
    public float RotationSpeed { get; set; }

    private CanvasItem? _target;
    private Vector2 _baseScale = Vector2.One;
    private Vector2 _shownScale = Vector2.One;
    private Color _baseColor = Colors.White;
    private float _time;
    private float _phase;

    public override void _Ready()
    {
        _target = GetParent() as CanvasItem;
        if (_target is Node2D node)
        {
            _baseScale = _shownScale = node.Scale;
        }
        if (_target != null)
        {
            _baseColor = _target.SelfModulate;
        }
        // 同じ種類のものが一斉に同じ明滅をしないよう、開始位置をずらす
        _phase = (float)new Random((int)(GetInstanceId() & 0x7fffffff)).NextDouble() * 20f;
    }

    public override void _Process(double delta)
    {
        if (_target == null)
        {
            return;
        }
        _time += (float)delta;
        float t = (_time + _phase) * Speed;
        // 2つの波を重ねて不規則に見せる（0〜1）
        float wave = 0.5f + 0.5f * (0.6f * Mathf.Sin(t) + 0.4f * Mathf.Sin(t * 2.7f + 1.3f));
        float brightness = Mathf.Lerp(BrightnessMin, BrightnessMax, wave);
        _target.SelfModulate = new Color(_baseColor.R * brightness, _baseColor.G * brightness, _baseColor.B * brightness, _baseColor.A);
        if (_target is Node2D node)
        {
            if (ScaleJitter > 0f)
            {
                // ほかから大きさを変えられたら、それを元の大きさとして揺らす（爆風は範囲に合わせて広がる）
                if (node.Scale != _shownScale)
                {
                    _baseScale = node.Scale;
                }
                node.Scale = _shownScale = _baseScale * (1f + ScaleJitter * (wave * 2f - 1f));
            }
            if (RotationSpeed != 0f)
            {
                node.Rotation += RotationSpeed * (float)delta;
            }
        }
    }
}
