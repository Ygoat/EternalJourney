namespace EternalJourney.Common.Effects;

using System;
using Godot;

/// <summary>
/// 親の Node2D を元の位置のまわりで前後左右にゆっくり漂わせる（宇宙を進んでいる見た目の演出）。
/// 周期の違う波を重ねて、同じ動きの繰り返しに見えないようにする。横に流れるときは少し傾ける
/// </summary>
public partial class SpaceDrift : Node
{
    /// <summary>
    /// 左右の揺れ幅（px）
    /// </summary>
    [Export]
    public float AmplitudeX { get; set; } = 12f;

    /// <summary>
    /// 前後の揺れ幅（px）
    /// </summary>
    [Export]
    public float AmplitudeY { get; set; } = 9f;

    /// <summary>
    /// 揺れの速さの倍率
    /// </summary>
    [Export]
    public float Speed { get; set; } = 1f;

    /// <summary>
    /// 横に流れる速さに応じた傾き（度。最大でこの角度）
    /// </summary>
    [Export]
    public float MaxTiltDeg { get; set; } = 2.5f;

    /// <summary>
    /// 細かな振動の幅（px。エンジンの振動）
    /// </summary>
    [Export]
    public float Jitter { get; set; } = 0.6f;

    /// <summary>
    /// 元の位置からのずれ（px。登場などで親を動かすときに使う。漂う動きはこれに重なる）
    /// </summary>
    [Export]
    public Vector2 Offset
    {
        get => _offset;
        set
        {
            if (_target != null)
            {
                // 次の更新を待たずに動かす（1フレームだけ元の位置に見えるのを防ぐ）
                _target.Position += value - _offset;
            }
            _offset = value;
        }
    }

    /// <summary>
    /// 元の向きからの傾き（度。落ちていくときなどに親を傾ける。漂う傾きはこれに重なる）
    /// </summary>
    [Export]
    public float TiltDeg { get; set; }

    private Vector2 _offset;
    private Node2D? _target;
    private Vector2 _basePosition;
    private float _baseRotation;
    private float _time;
    private float _phaseX;
    private float _phaseY;

    public override void _Ready()
    {
        _target = GetParent() as Node2D;
        if (_target == null)
        {
            return;
        }
        _basePosition = _target.Position;
        _baseRotation = _target.Rotation;
        var random = new Random((int)(GetInstanceId() & 0x7fffffff));
        _phaseX = (float)random.NextDouble() * 50f;
        _phaseY = (float)random.NextDouble() * 50f;
    }

    public override void _Process(double delta)
    {
        if (_target == null)
        {
            return;
        }
        _time += (float)delta * Speed;
        Vector2 offset = OffsetAt(_time);
        // 横の移動速度（差分）から傾きを決める。右へ流れるときは右に傾く
        float vx = (OffsetAt(_time + 0.05f).X - offset.X) / 0.05f;
        float tilt = Mathf.DegToRad(MaxTiltDeg) * Mathf.Clamp(vx / Mathf.Max(AmplitudeX, 0.01f), -1f, 1f);
        Vector2 jitter = new(
            Jitter * Mathf.Sin(_time * 37f + _phaseX),
            Jitter * Mathf.Sin(_time * 41f + _phaseY));
        _target.Position = _basePosition + _offset + offset + jitter;
        _target.Rotation = _baseRotation + tilt + Mathf.DegToRad(TiltDeg);
    }

    /// <summary>
    /// 時刻 t での元の位置からのずれ（周期の違う波を重ねる）
    /// </summary>
    private Vector2 OffsetAt(float t)
    {
        float x = 0.6f * Mathf.Sin(t * 0.53f + _phaseX)
            + 0.3f * Mathf.Sin(t * 1.27f + _phaseX * 1.7f)
            + 0.1f * Mathf.Sin(t * 2.9f + _phaseX * 0.3f);
        float y = 0.55f * Mathf.Sin(t * 0.71f + _phaseY)
            + 0.3f * Mathf.Sin(t * 1.63f + _phaseY * 1.3f)
            + 0.15f * Mathf.Sin(t * 3.1f + _phaseY * 0.7f);
        return new Vector2(x * AmplitudeX, y * AmplitudeY);
    }

    public override void _ExitTree()
    {
        // 外したときは元の位置に戻す
        if (_target != null && IsInstanceValid(_target))
        {
            _target.Position = _basePosition;
            _target.Rotation = _baseRotation;
        }
    }
}
