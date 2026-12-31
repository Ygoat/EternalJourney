namespace EternalJourney.BattleUI;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Common.Effects;
using Godot;

/// <summary>
/// 1分間に積み上げたダメージのカウンターのインターフェース
/// </summary>
public interface IDamageCounter : IControl
{
    /// <summary>
    /// 積み上げたダメージを出す（増えるたびに小さく弾む）
    /// </summary>
    /// <param name="text">数字</param>
    /// <param name="level">段階（高いほど大きく、強く光らせる）</param>
    /// <param name="raised">段階が上がった（弾ませて火花を散らす）</param>
    void ShowDamage(string text, int level, bool raised);

    /// <summary>
    /// 今の DPS を出す
    /// </summary>
    /// <param name="text">表示</param>
    /// <param name="level">高さの段階（高いほど大きく、熱い色にする）</param>
    /// <param name="raised">段階が上がった（弾ませる）</param>
    void ShowDps(string text, int level, bool raised);

    /// <summary>
    /// 1分間のダメージをスコアに換算したことを知らせる
    /// </summary>
    /// <param name="damage">1分間のダメージ</param>
    /// <param name="score">加算したスコア</param>
    /// <param name="level">届いた段階（高いほど派手に知らせる）</param>
    void ShowBonus(string damage, string score, int level);

    /// <summary>
    /// 半透明にし始める／やめる
    /// </summary>
    void SetFaded(bool faded);
}

/// <summary>
/// 1分間に積み上げたダメージのカウンター（積み上がるほど、大きな文字・熱い色・強い光にする）。下に今の DPS も添える
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class DamageCounter : Control, IDamageCounter
{
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>
    /// 段階ごとの見た目
    /// </summary>
    /// <param name="FontSize">ダメージの文字の大きさ</param>
    /// <param name="DpsFontSize">DPS の文字の大きさ</param>
    /// <param name="Color">文字と光の色</param>
    /// <param name="Glow">光の強さ</param>
    /// <param name="PulseSpeed">光の脈打つ速さ（1秒あたりの回数）</param>
    /// <param name="SparkInterval">火花を散らす間隔（秒。0 なら散らさない）</param>
    /// <param name="IdleAlpha">戦闘中の不透明度</param>
    private readonly record struct Style(
        int FontSize, int DpsFontSize, Color Color, float Glow, float PulseSpeed, float SparkInterval, float IdleAlpha);

    private static readonly Style[] Styles =
    {
        new(32, 22, new Color(0.82f, 0.89f, 1f), 0f, 0f, 0f, 0.6f),
        new(38, 23, new Color(0.45f, 0.93f, 1f), 0.45f, 0.6f, 0f, 0.7f),
        new(44, 24, new Color(0.55f, 1f, 0.5f), 0.6f, 0.8f, 0f, 0.8f),
        new(50, 26, new Color(1f, 0.88f, 0.3f), 0.75f, 1.1f, 0f, 0.88f),
        new(58, 28, new Color(1f, 0.6f, 0.2f), 0.9f, 1.5f, 0.6f, 0.94f),
        new(66, 30, new Color(1f, 0.36f, 0.5f), 1f, 2f, 0.25f, 0.98f),
    };

    /// <summary>
    /// 光らせないときの縁取りの色
    /// </summary>
    private static readonly Color OutlineColor = new(0.02f, 0.03f, 0.1f);

    #region Exports
    /// <summary>
    /// 段階が上がったときに弾む大きさ（元の大きさに足す割合）
    /// </summary>
    [Export]
    public float RaiseKick { get; set; } = 0.4f;

    /// <summary>
    /// 数字が増えるたびに弾む大きさと、続けて増えたときの上限
    /// </summary>
    [Export]
    public float GainKick { get; set; } = 0.03f;

    [Export]
    public float MaxGainKick { get; set; } = 0.12f;

    /// <summary>
    /// 弾みが収まる速さ（1秒あたりに縮む割合）
    /// </summary>
    [Export]
    public float KickDamping { get; set; } = 7f;

    /// <summary>
    /// ボーナスの知らせを出しておく時間（秒）
    /// </summary>
    [Export]
    public float BonusTime { get; set; } = 2.6f;
    #endregion Exports

    #region Nodes
    [Node]
    public Label Number { get; set; } = default!;

    [Node]
    public Label Caption { get; set; } = default!;

    /// <summary>
    /// 今の DPS
    /// </summary>
    [Node]
    public Label DpsLabel { get; set; } = default!;

    /// <summary>
    /// 数字の後ろの光（同じ数字の太い縁取りを、薄く重ねてにじませる）
    /// </summary>
    [Node]
    public Label Glow { get; set; } = default!;

    [Node]
    public Control Bonus { get; set; } = default!;

    [Node]
    public Label BonusDamage { get; set; } = default!;

    [Node]
    public Label BonusScore { get; set; } = default!;

    [Node]
    public HoverFade Fade { get; set; } = default!;
    #endregion Nodes

    private Style _style = Styles[0];

    /// <summary>
    /// 光を脈打たせるための時間（秒）
    /// </summary>
    private float _time;

    private float _sparkTime;

    /// <summary>
    /// 今の弾みの大きさ
    /// </summary>
    private float _kick;

    private float _dpsKick;

    /// <summary>
    /// 見出しと数字の間隔（px）
    /// </summary>
    private const float CAPTION_GAP = 10f;

    private Tween? _notice;

    private Vector2 _bonusPosition;

    public void OnReady()
    {
        _bonusPosition = Bonus.Position;
        Bonus.Hide();
        Apply(0);
        PlaceCaption();
        SetProcess(true);
    }

    /// <inheritdoc/>
    public void ShowDamage(string text, int level, bool raised)
    {
        Number.Text = text;
        Glow.Text = text;
        Apply(level);
        PlaceCaption();
        if (raised)
        {
            _kick = RaiseKick;
            Spark(14, 260f);
        }
        else if (_kick < MaxGainKick)
        {
            _kick = Mathf.Min(MaxGainKick, _kick + GainKick);
        }
    }

    /// <inheritdoc/>
    public void ShowDps(string text, int level, bool raised)
    {
        Style style = StyleOf(level);
        DpsLabel.Text = text;
        DpsLabel.AddThemeFontSizeOverride("font_size", style.DpsFontSize);
        DpsLabel.AddThemeColorOverride("font_color", style.Color);
        DpsLabel.AddThemeColorOverride("font_outline_color", OutlineColor.Lerp(style.Color, 0.35f * style.Glow));
        if (raised)
        {
            _dpsKick = RaiseKick;
        }
    }

    /// <inheritdoc/>
    public void ShowBonus(string damage, string score, int level)
    {
        Style reached = StyleOf(level);
        BonusDamage.Text = damage;
        BonusScore.Text = score;
        BonusScore.AddThemeColorOverride("font_color", reached.Color);
        _notice?.Kill();
        Bonus.Show();
        Bonus.Modulate = Colors.White;
        Bonus.PivotOffset = Bonus.Size / 2f;
        Bonus.Scale = Vector2.One * 0.4f;
        Bonus.Position = _bonusPosition;
        _notice = CreateTween();
        _notice.TweenProperty(Bonus, "scale", Vector2.One, 0.35f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _notice.TweenInterval(BonusTime);
        _notice.TweenProperty(Bonus, "modulate:a", 0f, 0.4f);
        _notice.Parallel().TweenProperty(Bonus, "position:y", _bonusPosition.Y - 16f, 0.4f);
        _notice.TweenCallback(Callable.From(Bonus.Hide));
        SparkBurst.Spawn(this, Bonus.GetGlobalRect().GetCenter(), reached.Color, 12 + (level * 8), 260f + (level * 40f), 0.5f);
    }

    /// <inheritdoc/>
    public void SetFaded(bool faded) => Fade.SetActive(faded);

    public void OnProcess(double delta)
    {
        _time += (float)delta;
        float wave = 0.5f + (0.5f * Mathf.Sin(_time * _style.PulseSpeed * Mathf.Tau));
        Glow.SelfModulate = new Color(_style.Color, _style.Glow * Mathf.Lerp(0.55f, 1f, wave));
        // 弾んでいる間は、大きさに合わせて白く光らせる
        float damping = Mathf.Exp(-KickDamping * (float)delta);
        _kick *= damping;
        _dpsKick *= damping;
        Kick(Number, new Vector2(Number.Size.X / 2f, Number.Size.Y), _kick);
        Kick(DpsLabel, DpsLabel.Size / 2f, _dpsKick);
        if (_style.SparkInterval <= 0f)
        {
            return;
        }
        _sparkTime += (float)delta;
        if (_sparkTime >= _style.SparkInterval)
        {
            _sparkTime = 0f;
            Spark(3, 150f);
        }
    }

    private void Apply(int level)
    {
        Style style = StyleOf(level);
        _style = style;
        Number.AddThemeFontSizeOverride("font_size", style.FontSize);
        Glow.AddThemeFontSizeOverride("font_size", style.FontSize);
        Number.AddThemeColorOverride("font_color", style.Color);
        // 隣の数字との隙間を埋めて、後ろの光が筋になって見えないようにする
        Number.AddThemeConstantOverride("outline_size", style.FontSize / 4);
        // 光が強いほど、縁取りも同じ色に染めて輝いて見せる
        Number.AddThemeColorOverride("font_outline_color", OutlineColor.Lerp(style.Color, 0.45f * style.Glow));
        Caption.AddThemeColorOverride("font_color", style.Color);
        Fade.IdleAlpha = style.IdleAlpha;
    }

    /// <summary>
    /// 見出しを数字のすぐ左に、文字の下端をそろえて置く。見出しと数字を合わせて中央に見えるよう、数字は右へずらす
    /// </summary>
    private void PlaceCaption()
    {
        float shift = (Caption.Size.X + CAPTION_GAP) / 2f;
        Number.Position = Number.Position with { X = shift };
        float textLeft = shift + ((Number.Size.X - Number.GetMinimumSize().X) / 2f);
        float bottom = Number.Position.Y + Number.Size.Y - Descent(Number) + Descent(Caption);
        Caption.Position = new Vector2(textLeft - CAPTION_GAP - Caption.Size.X, bottom - Caption.Size.Y);
    }

    private static float Descent(Label label) =>
        label.GetThemeFont("font").GetDescent(label.GetThemeFontSize("font_size"));

    private static void Kick(Label label, Vector2 pivot, float amount)
    {
        label.PivotOffset = pivot;
        label.Scale = Vector2.One * (1f + amount);
        label.SelfModulate = (Colors.White * (1f + (amount * 2f))) with { A = 1f };
    }

    private static Style StyleOf(int level) => Styles[Mathf.Clamp(level, 0, Styles.Length - 1)];

    private void Spark(int count, float speed) =>
        SparkBurst.Spawn(this, Number.GetGlobalRect().GetCenter(), _style.Color, count, speed, 0.4f);
}
