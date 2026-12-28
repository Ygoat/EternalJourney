namespace EternalJourney.Enemy.Summoner;

using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// 召喚型ボスの盾（表示だけ）。機体の前に、ドットの弧を2重に描く
/// </summary>
public partial class SummonerShield : Node2D
{
    /// <summary>
    /// 盾の半径（px）
    /// </summary>
    [Export]
    public float Radius { get; set; } = 112f;

    /// <summary>
    /// 弧の広がり（度。機体の正面が中心）
    /// </summary>
    [Export]
    public float ArcDeg { get; set; } = 150f;

    [Export]
    public Color Color { get; set; } = new(0.6f, 1f, 0.7f, 1f);

    /// <summary>
    /// 出し切った量（0〜1）
    /// </summary>
    private float _amount;

    private bool _active;

    private float _time;

    public void SetActive(bool active) => _active = active;

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _amount = Mathf.MoveToward(_amount, _active ? 1f : 0f, (float)delta * 3f);
        Visible = _amount > 0f;
        if (Visible)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        float half = Mathf.DegToRad(ArcDeg) * 0.5f * _amount;
        for (int layer = 0; layer < 2; layer++)
        {
            float radius = Radius + layer * 10f;
            int dots = Mathf.CeilToInt(half * 2f * radius / (PixelFx.DOT * 2f));
            for (int i = 0; i <= dots; i++)
            {
                float angle = Mathf.Lerp(-half, half, i / (float)Mathf.Max(1, dots));
                // 光の帯が端から端へ流れる
                float wave = 0.55f + 0.45f * Mathf.Sin(angle * 6f - _time * 5f + layer);
                Color color = Color;
                color.A *= wave * (layer == 0 ? 1f : 0.5f);
                PixelFx.DrawDot(this, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, layer == 0 ? 3 : 2, color);
            }
        }
    }
}
