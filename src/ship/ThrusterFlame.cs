namespace EternalJourney.Ship;

using System;
using Godot;

/// <summary>
/// スラスターのバーナー（炎のゆらぎアニメーション）
/// 炎の画像の長さ・太さ・明るさを毎フレーム少しずつ揺らす表示部品（ゲームの状態は持たない）
/// </summary>
public partial class ThrusterFlame : Node2D
{
    /// <summary>
    /// 炎の外側（大きく淡い炎）
    /// </summary>
    [Export]
    public Sprite2D? Outer { get; set; }

    /// <summary>
    /// 炎の芯（小さく明るい炎）
    /// </summary>
    [Export]
    public Sprite2D? Core { get; set; }

    /// <summary>
    /// 揺らぎの速さ（回/秒）
    /// </summary>
    [Export]
    public float FlickerSpeed { get; set; } = 14f;

    /// <summary>
    /// 炎の長さの揺れ幅（割合）
    /// </summary>
    [Export]
    public float LengthJitter { get; set; } = 0.25f;

    /// <summary>
    /// ゆっくりした噴射の強弱の大きさ（炎の長さに対する割合）
    /// </summary>
    [Export]
    public float SurgeAmount { get; set; } = 0.3f;

    /// <summary>
    /// 噴射の粒を出すか（数の多い敵船では出さず、自機だけで出す）
    /// </summary>
    [Export]
    public bool ExhaustEnabled { get; set; }

    private Vector2 _outerScale;
    private Vector2 _coreScale;
    private float _time;
    private float _phase;

    public override void _Ready()
    {
        _outerScale = Outer?.Scale ?? Vector2.One;
        _coreScale = Core?.Scale ?? Vector2.One;
        if (GetNodeOrNull<CpuParticles2D>("Exhaust") is CpuParticles2D exhaust)
        {
            exhaust.Emitting = ExhaustEnabled;
        }
        // スラスターごとに揺れのタイミングをずらす
        _phase = (float)new Random(GetInstanceId().GetHashCode()).NextDouble() * 10f;
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        float t = (_time + _phase) * FlickerSpeed;
        // 速い揺れと遅い揺れを重ねて、不規則に見せる
        float wave = 0.6f * Mathf.Sin(t) + 0.4f * Mathf.Sin(t * 2.3f + 1.7f);
        // ゆっくりした噴射の強弱（加速しているように見せる）
        float surge = SurgeAmount * Mathf.Sin((_time + _phase) * 0.9f) * Mathf.Sin((_time + _phase) * 0.37f + 0.6f);
        float length = 1f + LengthJitter * wave + surge;
        float width = 1f - 0.08f * wave;
        if (Outer != null)
        {
            Outer.Scale = new Vector2(_outerScale.X * width, _outerScale.Y * length);
            Outer.Modulate = new Color(Outer.Modulate, 0.75f + 0.2f * wave);
        }
        if (Core != null)
        {
            Core.Scale = new Vector2(_coreScale.X, _coreScale.Y * (1f + 0.15f * wave));
        }
    }
}
