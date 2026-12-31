namespace EternalJourney.Ship;

using Godot;

/// <summary>
/// 追加HPがある間、船の輪郭を縁取る金色の光（形は ShipShield と同じシェーダーが、船の絵から作る）
/// </summary>
public partial class ShellAura : Sprite2D
{
    private const string SHADER = "res://assets/pixel/fx/shield_rim.gdshader";

    /// <summary>
    /// この量で、いちばん明るくなる
    /// </summary>
    private const float FULL_AMOUNT = 120f;

    private const float MIN_LIGHT = 0.35f;

    private const float MAX_LIGHT = 0.9f;

    private ShaderMaterial _material = default!;

    public override void _Ready()
    {
        _material = new ShaderMaterial { Shader = GD.Load<Shader>(SHADER) };
        _material.SetShaderParameter("rim_color", new Color(1f, 0.7f, 0.2f));
        _material.SetShaderParameter("core_color", new Color(1f, 0.95f, 0.7f));
        Material = _material;
        Visible = false;
    }

    /// <summary>
    /// 追加HPの量に合わせて光らせる（0 なら消す）
    /// </summary>
    public void SetAmount(float amount)
    {
        Visible = amount > 0f;
        _material.SetShaderParameter("steady", Mathf.Lerp(MIN_LIGHT, MAX_LIGHT, Mathf.Min(1f, amount / FULL_AMOUNT)));
    }
}
