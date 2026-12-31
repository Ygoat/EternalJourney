namespace EternalJourney.Weapon.Laser;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Consts;
using EternalJourney.Enemy.Base;
using Godot;

/// <summary>
/// 研究の「多連射」で増えたレーザーの射線1本。本線と同じ太さの判定を持ち、見た目は威力に合わせて細くする。
/// 長さと当たる敵は、親のレーザー武器から指示されたときに調べる
/// </summary>
public partial class SideBeam : Node2D
{
    /// <summary>
    /// 本線に対する、見た目の太さの割合
    /// </summary>
    private const float WIDTH_RATE = 0.55f;

    /// <summary>
    /// 貫通する射線が、1回に当たる敵の数の上限
    /// </summary>
    private const int MAX_HITS = 32;

    private readonly Line2D _glow = new();
    private readonly Line2D _beam = new();

    private bool _piercing;
    private float _thickness;

    /// <summary>
    /// 今の長さ（武器ローカル座標）
    /// </summary>
    private float _reach;

    /// <summary>
    /// 射線の先で止まっている敵（貫通する射線では使わない）
    /// </summary>
    private Area2D? _blocker;

    /// <summary>
    /// 色と、敵を貫くかを設定する（ツリーに入れる前に呼ぶ）
    /// </summary>
    public void Configure(Color color, bool piercing)
    {
        _piercing = piercing;
        foreach ((Line2D line, Color tint) in new[]
        {
            (_glow, new Color(color, 0.3f)),
            (_beam, color.Lerp(Colors.White, 0.4f)),
        })
        {
            line.DefaultColor = tint;
            line.Material = PixelFx.Add;
            line.Points = new[] { Vector2.Zero, Vector2.Zero };
            AddChild(line);
        }
    }

    /// <summary>
    /// 見た目と判定の太さを、本線に合わせる
    /// </summary>
    public void SetThickness(float thickness)
    {
        if (thickness == _thickness)
        {
            return;
        }
        _thickness = thickness;
        _glow.Width = thickness * 2.4f * WIDTH_RATE;
        _beam.Width = thickness * 0.7f * WIDTH_RATE;
    }

    /// <summary>
    /// 射線を伸ばし、貫通しない射線は最初の敵で止める
    /// </summary>
    /// <param name="step">このフレームで伸びる長さ</param>
    /// <param name="max">最大の長さ</param>
    public void Extend(float step, float max)
    {
        _reach = Mathf.Min(_reach + step, max);
        _blocker = null;
        if (!_piercing)
        {
            var query = PhysicsRayQueryParameters2D.Create(GlobalPosition, ToGlobal(new Vector2(_reach, 0f)), CollisionEntity.Enemy);
            query.CollideWithAreas = true;
            query.CollideWithBodies = false;
            Godot.Collections.Dictionary hit = GetWorld2D().DirectSpaceState.IntersectRay(query);
            if (hit.Count > 0)
            {
                _blocker = hit["collider"].As<Area2D>();
                _reach = ToLocal(hit["position"].AsVector2()).X;
            }
        }
        _glow.SetPointPosition(1, new Vector2(_reach, 0f));
        _beam.SetPointPosition(1, new Vector2(_reach, 0f));
        Visible = true;
    }

    /// <summary>
    /// 今、射線に触れている敵
    /// </summary>
    public IReadOnlyList<IBaseEnemy> Hits()
    {
        if (!Visible)
        {
            return Array.Empty<IBaseEnemy>();
        }
        if (!_piercing)
        {
            return _blocker is IBaseEnemy enemy ? new[] { enemy } : Array.Empty<IBaseEnemy>();
        }
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = new RectangleShape2D { Size = new Vector2(Mathf.Max(1f, _reach), _thickness) },
            Transform = GlobalTransform * new Transform2D(0f, new Vector2(_reach / 2f, 0f)),
            CollisionMask = CollisionEntity.Enemy,
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
        return GetWorld2D().DirectSpaceState.IntersectShape(query, MAX_HITS)
            .Select(hit => hit["collider"].AsGodotObject()).OfType<IBaseEnemy>().ToArray();
    }

    /// <summary>
    /// 照射をやめる（次は根元から伸ばし直す）
    /// </summary>
    public void Retract()
    {
        _reach = 0f;
        _blocker = null;
        Visible = false;
    }
}
