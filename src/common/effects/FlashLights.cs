namespace EternalJourney.Common.Effects;

using Godot;

/// <summary>
/// 爆発や発射の一瞬の光（点光源）をまとめて持つ表示部品。数に上限を置いて使い回し、足りないときは光らせない
/// 照らすのは LightMask に LIT_MASK を入れたスプライトだけで、UI には当たらない
/// </summary>
public partial class FlashLights : Node2D
{
    /// <summary>
    /// 光を受けるスプライトの LightMask
    /// </summary>
    public const int LIT_MASK = 2;

    /// <summary>
    /// 光源のテクスチャの半径（px）
    /// </summary>
    private const float TEXTURE_RADIUS = 64f;

    /// <summary>
    /// シーン内から探すためのグループ名
    /// </summary>
    private static readonly StringName _group = "flash_lights";

    /// <summary>
    /// 同時に光らせる数の上限
    /// </summary>
    [Export]
    public int MaxLights { get; set; } = 10;

    /// <summary>
    /// 光源の高さ（法線マップの陰影の付き方に効く。低いほど横から照らす）
    /// </summary>
    [Export]
    public float LightHeight { get; set; } = 36f;

    private PointLight2D[] _lights = System.Array.Empty<PointLight2D>();

    public override void _Ready()
    {
        AddToGroup(_group);
        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetColor(1, new Color(1f, 1f, 1f, 0f));
        var texture = new GradientTexture2D
        {
            Gradient = gradient,
            Width = (int)TEXTURE_RADIUS * 2,
            Height = (int)TEXTURE_RADIUS * 2,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f),
        };
        _lights = new PointLight2D[MaxLights];
        for (int i = 0; i < _lights.Length; i++)
        {
            _lights[i] = new PointLight2D
            {
                Texture = texture,
                Enabled = false,
                Height = LightHeight,
                RangeItemCullMask = LIT_MASK,
            };
            AddChild(_lights[i]);
        }
    }

    /// <summary>
    /// 指定した場所を一瞬光らせる（同じシーンに FlashLights がなければ何もしない）
    /// </summary>
    /// <param name="from">呼び出し元のノード</param>
    /// <param name="globalPosition">光の中心</param>
    /// <param name="color">光の色</param>
    /// <param name="radius">届く半径（px）</param>
    /// <param name="energy">明るさ</param>
    /// <param name="duration">消えるまでの秒数</param>
    public static void Flash(Node from, Vector2 globalPosition, Color color, float radius, float energy, float duration)
    {
        if (from.IsInsideTree() && from.GetTree().GetFirstNodeInGroup(_group) is FlashLights lights)
        {
            lights.Play(globalPosition, color, radius, energy, duration);
        }
    }

    private void Play(Vector2 globalPosition, Color color, float radius, float energy, float duration)
    {
        foreach (PointLight2D light in _lights)
        {
            if (light.Enabled)
            {
                continue;
            }
            light.GlobalPosition = globalPosition;
            light.Color = color;
            light.TextureScale = radius / TEXTURE_RADIUS;
            light.Energy = energy;
            light.Enabled = true;
            Tween tween = light.CreateTween();
            tween.TweenProperty(light, "energy", 0f, duration).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
            tween.TweenCallback(Callable.From(() => light.Enabled = false));
            return;
        }
    }
}
