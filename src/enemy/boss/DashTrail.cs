namespace EternalJourney.Enemy.Boss;

using System.Collections.Generic;
using Godot;

/// <summary>
/// 速く動いている間だけ残る残像（表示だけ）。親の動きを見て、機体の絵を薄く残していく
/// </summary>
public partial class DashTrail : Node2D
{
    /// <summary>
    /// 残像の色
    /// </summary>
    [Export]
    public Color Color { get; set; } = new(1f, 0.45f, 0.4f, 0.55f);

    /// <summary>
    /// 残像の元になる機体の絵
    /// </summary>
    [Export]
    public Sprite2D? Source { get; set; }

    /// <summary>
    /// 残像が出始める速さ（px/秒）
    /// </summary>
    private const float MIN_SPEED = 380f;

    /// <summary>
    /// 残像を置く間隔（px）と、消えるまでの時間（秒）
    /// </summary>
    private const float SPACING = 34f;

    private const float LIFETIME = 0.32f;

    /// <summary>
    /// これより大きく飛んだら、出現し直したとみなす（px）
    /// </summary>
    private const float JUMP = 160f;

    private readonly List<(Transform2D Pose, float Age)> _ghosts = new();

    private Vector2? _last;

    private float _travelled;

    public override void _Ready() => TopLevel = true;

    /// <summary>
    /// プールへ返るたびに、残像を消す
    /// </summary>
    public override void _ExitTree()
    {
        _ghosts.Clear();
        _last = null;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Source == null)
        {
            return;
        }
        Vector2 position = Source.GlobalPosition;
        float step = _last is Vector2 last ? last.DistanceTo(position) : 0f;
        _last = position;
        if (step < JUMP && step > MIN_SPEED * (float)delta)
        {
            _travelled += step;
            if (_travelled >= SPACING)
            {
                _travelled = 0f;
                _ghosts.Add((Source.GlobalTransform, 0f));
            }
        }
        if (_ghosts.Count == 0)
        {
            return;
        }
        for (int i = 0; i < _ghosts.Count; i++)
        {
            _ghosts[i] = (_ghosts[i].Pose, _ghosts[i].Age + (float)delta);
        }
        _ghosts.RemoveAll(ghost => ghost.Age >= LIFETIME);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Source?.Texture is not Texture2D texture)
        {
            return;
        }
        foreach ((Transform2D pose, float age) in _ghosts)
        {
            DrawSetTransformMatrix(pose);
            DrawTexture(texture, -texture.GetSize() / 2f, new Color(Color, Color.A * (1f - (age / LIFETIME))));
        }
    }
}
