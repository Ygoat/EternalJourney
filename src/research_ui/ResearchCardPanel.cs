namespace EternalJourney.ResearchUI;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Common.Effects;
using EternalJourney.ResearchUI.State;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// 研究カード1枚のインターフェース
/// </summary>
public interface IResearchCardPanel : IButton
{
    /// <summary>
    /// 表示内容と、レアリティに応じた輝きを反映する（ツリーに追加した後に呼ぶ）
    /// </summary>
    void Apply(ResearchUILogic.CardView view);

    /// <summary>
    /// カードを見せる。もう見せていれば何もせず false を返す
    /// </summary>
    /// <param name="flip">めくる動きを付ける</param>
    bool Reveal(bool flip);

    /// <summary>
    /// 選び終わった見た目にする（もう押せない）
    /// </summary>
    /// <param name="picked">このカードが選ばれた（false なら暗くする）</param>
    void Settle(bool picked);
}

/// <summary>
/// 研究カード1枚。立体の枠・窓の中の紋章・後光を重ねて HD-2D 風に見せる。
/// 文字列はロジックが組み立てたものをそのまま出す
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class ResearchCardPanel : Button, IResearchCardPanel
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    /// <summary>
    /// もう見せたか
    /// </summary>
    private bool _revealed;

    private float _time;

    private Vector2 _bodyHome;

    private Vector2 _emblemHome;

    private Tween? _hoverTween;

    private Tween? _flipTween;
    #endregion State

    #region Exports
    /// <summary>
    /// 浮き沈みの幅（px）
    /// </summary>
    [Export]
    public float FloatHeight { get; set; } = 4f;

    /// <summary>
    /// カーソルが乗ったときの大きさ
    /// </summary>
    [Export]
    public float HoverScale { get; set; } = 1.05f;

    /// <summary>
    /// Auto モードに選ばれたときの大きさ
    /// </summary>
    [Export]
    public float PickedScale { get; set; } = 1.06f;

    /// <summary>
    /// めくった直後の後光の明るさ（倍率。すぐに元の明るさへ戻る）
    /// </summary>
    [Export]
    public float RevealFlare { get; set; } = 2.4f;
    #endregion Exports

    #region Nodes
    [Node]
    public ColorRect Aura { get; set; } = default!;

    [Node]
    public Control Body { get; set; } = default!;

    [Node]
    public ColorRect Window { get; set; } = default!;

    [Node]
    public Node2D EmblemRoot { get; set; } = default!;

    [Node]
    public Sprite2D Emblem { get; set; } = default!;

    [Node]
    public Sprite2D EmblemGlow { get; set; } = default!;

    [Node]
    public Sprite2D Frame { get; set; } = default!;

    [Node]
    public Sprite2D FrameGlow { get; set; } = default!;

    [Node]
    public CpuParticles2D Sparkles { get; set; } = default!;

    [Node]
    public CpuParticles2D Burst { get; set; } = default!;

    /// <summary>
    /// 種類の絵（取ったあと、画面の左に並ぶものと同じ）
    /// </summary>
    [Node]
    public ITextureRect TypeIcon { get; set; } = default!;

    [Node]
    public ILabel TargetLabel { get; set; } = default!;

    [Node]
    public ILabel NameLabel { get; set; } = default!;

    [Node]
    public ILabel ValueLabel { get; set; } = default!;

    [Node]
    public IRichTextLabel EffectLabel { get; set; } = default!;

    [Node]
    public ILabel HintLabel { get; set; } = default!;

    [Node]
    public ILabel RarityLabel { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 今の装備で効かないカードの暗さ
    /// </summary>
    private static readonly Color UselessColor = new(0.45f, 0.47f, 0.55f);

    /// <summary>
    /// 選ばれなかったカードの暗さ
    /// </summary>
    private static readonly Color UnpickedColor = new(0.35f, 0.37f, 0.45f);

    private CardShine _shine;

    public void OnReady()
    {
        _bodyHome = Body.Position;
        _emblemHome = EmblemRoot.Position;
        PivotOffset = CustomMinimumSize / 2f;
        // めくれるまでは見せず、押せないようにする（タップは演出を飛ばす操作になる）
        Modulate = new Color(1f, 1f, 1f, 0f);
        MouseFilter = MouseFilterEnum.Ignore;
        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
        SetProcess(true);
    }

    public void OnExitTree()
    {
        MouseEntered -= OnMouseEntered;
        MouseExited -= OnMouseExited;
    }

    /// <summary>
    /// ゆっくり浮き沈みさせる。紋章は枠より大きく動かして、奥行きを感じさせる
    /// </summary>
    public void OnProcess(double delta)
    {
        _time += (float)delta;
        Body.Position = _bodyHome + PixelFx.Snap(new Vector2(0f, Mathf.Sin(_time * 1.7f) * FloatHeight));
        EmblemRoot.Position = _emblemHome
            + PixelFx.Snap(new Vector2(Mathf.Cos(_time * 0.9f) * 2f, Mathf.Sin(_time * 1.7f + 0.9f) * FloatHeight));
    }

    /// <inheritdoc/>
    public void Apply(ResearchUILogic.CardView view)
    {
        Color color = ResearchCardStyle.RarityColor(view.Rarity);
        _shine = ResearchCardStyle.Shine(view.Rarity);
        // 隣のカードと動きがそろわないよう、並び順でずらす
        float phase = GetIndex() * 1.3f;
        _time = phase;

        TypeIcon.Texture = GD.Load<Texture2D>(view.IconPath);
        TargetLabel.Text = view.TargetText;
        NameLabel.Text = view.Name;
        ValueLabel.Text = view.Value;
        ValueLabel.Visible = view.Value.Length > 0;
        EffectLabel.Text = StatusText.Colorize(view.Effect);
        HintLabel.Text = view.Hint;
        HintLabel.Visible = view.Hint.Length > 0;
        RarityLabel.Text = view.RarityText;
        // 今の装備で効かないカードは、見て分かるように暗くする
        Body.Modulate = view.Works ? Colors.White : UselessColor;
        ValueLabel.Modulate = color.Lightened(0.35f);
        RarityLabel.Modulate = color.Lightened(0.25f);

        Frame.Texture = GD.Load<Texture2D>(ResearchCardStyle.BodyPath(view.Rarity));
        FrameGlow.Texture = GD.Load<Texture2D>(ResearchCardStyle.BodyGlowPath(view.Rarity));
        Emblem.Texture = GD.Load<Texture2D>(ResearchCardStyle.EmblemPath(view.Target));
        EmblemGlow.Texture = GD.Load<Texture2D>(ResearchCardStyle.EmblemGlowPath(view.Target));

        foreach (Sprite2D lit in new[] { Frame, Emblem })
        {
            var material = (ShaderMaterial)lit.Material;
            material.SetShaderParameter("light_color", color.Lightened(0.4f));
            material.SetShaderParameter("light_power", _shine.Light);
            material.SetShaderParameter("sheen_power", _shine.Sheen);
            material.SetShaderParameter("sheen_period", _shine.SheenPeriod);
            material.SetShaderParameter("rainbow", _shine.Rainbow);
            material.SetShaderParameter("phase", phase);
        }
        var window = (ShaderMaterial)Window.Material;
        window.SetShaderParameter("tint", color);
        window.SetShaderParameter("power", _shine.Window);
        window.SetShaderParameter("rainbow", _shine.Rainbow);
        window.SetShaderParameter("phase", phase);
        var aura = (ShaderMaterial)Aura.Material;
        aura.SetShaderParameter("tint", color);
        aura.SetShaderParameter("power", _shine.Aura);
        aura.SetShaderParameter("reach", _shine.Reach);
        aura.SetShaderParameter("beat", _shine.Beat);
        aura.SetShaderParameter("flame", _shine.Flame);
        aura.SetShaderParameter("rays", _shine.Rays);
        aura.SetShaderParameter("runners", _shine.Runners);
        aura.SetShaderParameter("rainbow", _shine.Rainbow);
        aura.SetShaderParameter("phase", phase);

        Sparkles.Amount = Mathf.Max(1, _shine.Sparkles);
        Sparkles.Color = color.Lightened(0.35f);
        Burst.Amount = Mathf.Max(1, _shine.Sparkles);
        Burst.Color = color.Lightened(0.35f);
    }

    /// <inheritdoc/>
    public bool Reveal(bool flip)
    {
        if (_revealed)
        {
            return false;
        }
        _revealed = true;
        MouseFilter = MouseFilterEnum.Stop;
        Sparkles.Emitting = _shine.Sparkles > 0;
        if (!flip)
        {
            Modulate = Colors.White;
            Scale = Vector2.One;
            return true;
        }

        Burst.Emitting = _shine.Sparkles > 0;
        Tween tween = _flipTween = CreateTween().SetParallel();
        tween.TweenProperty(this, "modulate:a", 1f, 0.12f);
        tween.TweenProperty(this, "scale", Vector2.One, 0.34f).From(new Vector2(0f, 1.12f))
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
        // 現れた瞬間だけ強く輝かせる
        tween.TweenProperty(Aura, "material:shader_parameter/power", _shine.Aura, 0.6f).From(_shine.Aura * RevealFlare)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        return true;
    }

    /// <inheritdoc/>
    public void Settle(bool picked)
    {
        _flipTween?.Kill();
        _hoverTween?.Kill();
        MouseFilter = MouseFilterEnum.Ignore;
        ZIndex = picked ? 1 : 0;
        Tween tween = CreateTween().SetParallel();
        tween.TweenProperty(this, "scale", Vector2.One * (picked ? PickedScale : 1f), 0.25f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
        tween.TweenProperty(this, "modulate", picked ? Colors.White : UnpickedColor, 0.2f);
        if (picked)
        {
            Burst.Restart();
            tween.TweenProperty(Aura, "material:shader_parameter/power", _shine.Aura, 0.6f).From(_shine.Aura * RevealFlare)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        }
    }

    private void OnMouseEntered() => Hover(true);

    private void OnMouseExited() => Hover(false);

    /// <summary>
    /// カーソルが乗ったら少し持ち上げる
    /// </summary>
    private void Hover(bool hovered)
    {
        if (!_revealed)
        {
            return;
        }
        ZIndex = hovered ? 1 : 0;
        _hoverTween?.Kill();
        _hoverTween = CreateTween();
        _hoverTween.TweenProperty(this, "scale", Vector2.One * (hovered ? HoverScale : 1f), 0.08f);
    }
}
