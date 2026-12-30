namespace EternalJourney.ResearchUI;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Game.Domain;
using EternalJourney.ResearchUI.State;
using Godot;

/// <summary>
/// 研究UIインターフェース
/// </summary>
public interface IResearchUI : ICanvasLayer
{
    /// <summary>
    /// カードを選ぶ
    /// </summary>
    void SelectCard(int index);
}

/// <summary>
/// 研究UI。溜め（渦・収束する光）→ 炸裂 → カードが1枚ずつめくれる演出を出す。
/// いつ何を出すか・どのカードかは ResearchUILogic が決め、ここでは動き・光・音だけを付ける
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class ResearchUI : CanvasLayer, IResearchUI
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IResearchUILogic ResearchUILogic { get; set; } = default!;

    public LogicBlock.Binding ResearchUIBinding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 溜めの長さ（秒。バトルで最初の研究）
    /// </summary>
    [Export]
    public float Duration { get; set; } = 2.4f;

    /// <summary>
    /// 溜めの長さ（秒。2回目からの研究）
    /// </summary>
    [Export]
    public float RepeatDuration { get; set; } = 1f;

    /// <summary>
    /// 提示するカードの枚数
    /// </summary>
    [Export]
    public int CardCount { get; set; } = 3;

    /// <summary>
    /// Auto モードでカードを見せてから選ぶまでの秒数（めくれる演出が終わるまで待つ）
    /// </summary>
    [Export]
    public float AutoPickDelay { get; set; } = 1.8f;

    /// <summary>
    /// Auto モードでカードを見せてから選ぶまでの秒数（2回目からの研究）
    /// </summary>
    [Export]
    public float RepeatAutoPickDelay { get; set; } = 0.8f;

    /// <summary>
    /// カード1枚のシーン
    /// </summary>
    [Export]
    public PackedScene CardScene { get; set; } = default!;

    /// <summary>
    /// 溜めの始めの色（レアリティをほのめかす前）
    /// </summary>
    [Export]
    public Color ChargeColor { get; set; } = new(0.35f, 0.85f, 1f);

    /// <summary>
    /// 炸裂からカードが出始めるまでの時間（秒）
    /// </summary>
    [Export]
    public float RevealDelay { get; set; } = 0.25f;

    /// <summary>
    /// カードが1枚ずつめくれる間隔（秒）
    /// </summary>
    [Export]
    public float RevealInterval { get; set; } = 0.16f;

    /// <summary>
    /// 2回目からの研究で、カードをめくる速さの倍率
    /// </summary>
    [Export]
    public float QuickRevealSpeed { get; set; } = 2.5f;
    #endregion Exports

    #region Nodes
    [Node]
    public Control Root { get; set; } = default!;

    [Node]
    public ColorRect Overlay { get; set; } = default!;

    [Node]
    public Node2D Fx { get; set; } = default!;

    [Node]
    public Sprite2D Vortex { get; set; } = default!;

    [Node]
    public Sprite2D RingOuter { get; set; } = default!;

    [Node]
    public Sprite2D RingInner { get; set; } = default!;

    [Node]
    public Sprite2D Core { get; set; } = default!;

    [Node]
    public CpuParticles2D Converge { get; set; } = default!;

    [Node]
    public CpuParticles2D Burst { get; set; } = default!;

    [Node]
    public Sprite2D Shockwave { get; set; } = default!;

    [Node]
    public Label TitleLabel { get; set; } = default!;

    [Node]
    public ILabel SubLabel { get; set; } = default!;

    [Node]
    public Label HintLabel { get; set; } = default!;

    [Node]
    public IHBoxContainer CardList { get; set; } = default!;

    [Node]
    public ColorRect Flash { get; set; } = default!;

    /// <summary>
    /// 溜めの小太鼓
    /// </summary>
    [Node]
    public AudioStreamPlayer RollSound { get; set; } = default!;

    /// <summary>
    /// 始まりのファンファーレ
    /// </summary>
    [Node]
    public AudioStreamPlayer StartFanfare { get; set; } = default!;

    /// <summary>
    /// カードが出るときのファンファーレ
    /// </summary>
    [Node]
    public AudioStreamPlayer RevealFanfare { get; set; } = default!;

    [Node]
    public AudioStreamPlayer FlipSound { get; set; } = default!;

    [Node]
    public AudioStreamPlayer RareSound { get; set; } = default!;

    [Node]
    public AudioStreamPlayer LegendSound { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    [Dependency]
    public IGameRepo GameRepo => this.DependOn<IGameRepo>();

    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());

    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());
    #endregion Dependencies

    /// <summary>
    /// 溜め中か
    /// </summary>
    private bool _charging;

    /// <summary>
    /// 溜めの進み具合（0〜1）
    /// </summary>
    private float _ratio;

    private float _time;

    private float _tickTimer;

    /// <summary>
    /// 一番良いレアリティの色（溜めの後半でほのめかす）
    /// </summary>
    private Color _teaseColor;

    private Vector2 _fxHome;

    private Tween? _revealTween;

    private Tween? _shakeTween;

    private readonly List<(ResearchCardPanel Card, ResearchRarity Rarity)> _cards = new();

    private readonly List<Tween> _loops = new();

    public void Setup()
    {
        ResearchUILogic = new ResearchUILogic();
        ResearchUIBinding = ResearchUILogic.Bind();
        // 一時停止中も動けるようにする（バトル本体だけを止める）
        ProcessMode = ProcessModeEnum.Always;
        Root.Visible = false;
        SetProcess(false);
    }

    public void OnResolved()
    {
        _fxHome = Fx.Position;
        ResearchUILogic.Set(BattleRepo);
        ResearchUILogic.Set(new ResearchUILogic.Settings(
            CardCount,
            new ResearchUILogic.Pace(Duration, AutoPickDelay),
            new ResearchUILogic.Pace(RepeatDuration, RepeatAutoPickDelay)));
        ResearchUILogic.Set(GameRepo);
        ResearchUILogic.Set(SaveRepo);
        ResearchUILogic.Set(AppRepo);
        ResearchUILogic.Set(new Random());

        ResearchUIBinding
            .OnOutput((in ResearchUILogic.Output.Opened output) => StartCharge(output.Title, output.BestRarity, output.FanfarePath))
            .OnOutput((in ResearchUILogic.Output.Progress output) => _ratio = output.Ratio)
            .OnOutput((in ResearchUILogic.Output.CardsShown output) =>
                Reveal(output.Title, output.Cards, output.BestRarity, output.Instant, output.Quick ? QuickRevealSpeed : 1f, output.Sounds))
            .OnOutput((in ResearchUILogic.Output.RevealSkipped _) => FinishReveal())
            .OnOutput((in ResearchUILogic.Output.CardPicked output) => ShowPicked(output.Index, output.Title))
            .OnOutput((in ResearchUILogic.Output.Closed _) => Close());

        Overlay.GuiInput += OnOverlayInput;
        ResearchUILogic.Start<ResearchUIState.Hidden>();
    }

    public void OnProcess(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        ResearchUILogic.Input(new ResearchUILogic.Input.Process(delta));
        if (_charging)
        {
            AnimateCharge(dt);
        }
        else
        {
            // 炸裂後もゆっくり回して余韻を残す
            Vortex.Rotation += 0.6f * dt;
            RingOuter.Rotation -= 0.3f * dt;
        }
    }

    public void SelectCard(int index) => ResearchUILogic.Input(new ResearchUILogic.Input.CardSelected(index));

    /// <summary>
    /// 画面（カード以外）のタップで演出を飛ばす
    /// </summary>
    private void OnOverlayInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true })
        {
            ResearchUILogic.Input(new ResearchUILogic.Input.Skip());
        }
    }

    // ---------------------------------------------------------------- 溜め

    private void StartCharge(string title, ResearchRarity best, string fanfarePath)
    {
        ClearCards();
        KillLoops();
        Root.Visible = true;
        Root.Position = Vector2.Zero;
        _charging = true;
        _ratio = 0f;
        _tickTimer = 0f;
        _teaseColor = best == ResearchRarity.Common ? ChargeColor : ResearchCardStyle.RarityColor(best);

        TitleLabel.Text = title;
        TitleLabel.Modulate = ChargeColor;
        TitleLabel.Scale = Vector2.One;
        SubLabel.Visible = false;
        HintLabel.Visible = true;
        Flash.Color = new Color(1f, 1f, 1f, 0f);
        Shockwave.Visible = false;

        Fx.Visible = true;
        Fx.Position = _fxHome;
        Core.Scale = Vector2.One * 0.15f;
        Converge.Emitting = true;

        Overlay.Color = new Color(Overlay.Color, 0f);
        CreateTween().TweenProperty(Overlay, "color:a", 0.92f, 0.2f);

        // 「TAP TO SKIP」を点滅させる
        Tween blink = CreateTween().SetLoops();
        blink.TweenProperty(HintLabel, "modulate:a", 0.25f, 0.5f);
        blink.TweenProperty(HintLabel, "modulate:a", 1f, 0.5f);
        _loops.Add(blink);

        // 前の研究の余韻が残っていたら、そちらは切り上げる
        FadeOut(RevealFanfare);
        PlayFanfare(StartFanfare, fanfarePath);
        SetProcess(true);
    }

    /// <summary>
    /// 切り替わるファンファーレを消す時間（秒）
    /// </summary>
    private const float FANFARE_FADE = 0.12f;

    private readonly Dictionary<AudioStreamPlayer, Tween> _fades = new();

    private void PlayFanfare(AudioStreamPlayer player, string path)
    {
        if (_fades.Remove(player, out Tween? fade))
        {
            fade.Kill();
        }
        player.VolumeLinear = 1f;
        player.Stream = GD.Load<AudioStream>(path);
        player.Play();
    }

    private void FadeOut(AudioStreamPlayer player)
    {
        if (!player.Playing)
        {
            return;
        }
        Tween fade = CreateTween();
        fade.TweenProperty(player, "volume_linear", 0f, FANFARE_FADE);
        fade.TweenCallback(Callable.From(player.Stop));
        _fades[player] = fade;
    }

    /// <summary>
    /// 溜めが進むほど速く・明るく・激しくし、後半で一番良いレアリティの色に染める
    /// </summary>
    private void AnimateCharge(float dt)
    {
        float r = _ratio;
        Vortex.Rotation += (2f + 12f * r * r) * dt;
        RingOuter.Rotation -= (1f + 6f * r) * dt;
        RingInner.Rotation += (3f + 14f * r) * dt;

        float pulse = 1f + 0.18f * Mathf.Sin(_time * (8f + 34f * r));
        Core.Scale = Vector2.One * (0.15f + 0.45f * r * r) * pulse;
        RingInner.Scale = Vector2.One * (0.5f - 0.18f * r) * (2f - pulse);

        float tease = Mathf.SmoothStep(0.45f, 0.95f, r);
        Color color = ChargeColor.Lerp(_teaseColor, tease);
        Core.Modulate = color.Lightened(0.4f);
        Vortex.Modulate = new Color(color, 0.25f + 0.35f * r);
        RingOuter.Modulate = new Color(color, 0.5f + 0.4f * r);
        RingInner.Modulate = new Color(color, 0.7f);
        Converge.Color = color;
        TitleLabel.Modulate = color.Lightened(0.3f);

        // 溜めが進むほど震える
        float shake = 1f + 7f * r * r;
        Fx.Position = _fxHome + new Vector2((float)GD.RandRange(-shake, shake), (float)GD.RandRange(-shake, shake));

        // 間隔がどんどん詰まる小太鼓（ドラムロール）
        _tickTimer -= dt;
        if (_tickTimer <= 0f)
        {
            _tickTimer = Mathf.Lerp(0.22f, 0.04f, r);
            RollSound.VolumeDb = Mathf.Lerp(ROLL_START_DB, ROLL_END_DB, r);
            RollSound.Play();
        }
    }

    /// <summary>
    /// 小太鼓の始めと終わりの音量（dB。だんだん大きくする）
    /// </summary>
    private const float ROLL_START_DB = -22f;
    private const float ROLL_END_DB = -12f;

    // ---------------------------------------------------------------- 炸裂とカード

    private void Reveal(
        string title, IReadOnlyList<ResearchUILogic.CardView> cards, ResearchRarity best, bool instant, float speed,
        ResearchUILogic.RevealSounds sounds)
    {
        _charging = false;
        Converge.Emitting = false;
        Fx.Position = _fxHome;
        Color bestColor = best == ResearchRarity.Common ? ChargeColor : ResearchCardStyle.RarityColor(best);

        // 閃光・衝撃波・飛び散る光
        Flash.Color = best >= ResearchRarity.Legendary ? new Color(1f, 0.85f, 0.4f, 0.95f) : new Color(1f, 1f, 1f, 0.85f);
        CreateTween().TweenProperty(Flash, "color:a", 0f, 0.45f).SetEase(Tween.EaseType.Out);
        Shockwave.Visible = true;
        Shockwave.Scale = Vector2.One * 0.1f;
        Shockwave.Modulate = bestColor;
        Tween ring = CreateTween().SetParallel();
        ring.TweenProperty(Shockwave, "scale", Vector2.One * 3.2f, 0.6f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        ring.TweenProperty(Shockwave, "modulate:a", 0f, 0.6f);
        Burst.Color = bestColor;
        Burst.Restart();
        Core.Scale = Vector2.One * 0.2f;
        Core.Modulate = bestColor.Lightened(0.5f);
        Shake(best >= ResearchRarity.Epic ? 16f : 9f, 0.35f);
        FadeOut(StartFanfare);
        PlayFanfare(RevealFanfare, sounds.FanfarePath);
        RareSound.PitchScale = sounds.AccentPitch;
        LegendSound.PitchScale = sounds.AccentPitch;

        TitleLabel.Text = title;
        TitleLabel.Modulate = bestColor.Lightened(0.2f);
        Punch(TitleLabel, 1.35f);
        SubLabel.Visible = true;
        HintLabel.Visible = !instant;

        ClearCards();
        for (int i = 0; i < cards.Count; i++)
        {
            int index = i;
            ResearchCardPanel card = CardScene.Instantiate<ResearchCardPanel>();
            card.Pressed += () => SelectCard(index);
            CardList.AddChild(card);
            card.Apply(cards[i]);
            _cards.Add((card, cards[i].Rarity));
        }

        _revealTween?.Kill();
        if (instant)
        {
            FinishReveal();
            return;
        }
        _revealTween = CreateTween().SetSpeedScale(speed);
        _revealTween.TweenInterval(RevealDelay);
        for (int i = 0; i < _cards.Count; i++)
        {
            (ResearchCardPanel card, ResearchRarity rarity) = _cards[i];
            int order = i;
            _revealTween.TweenCallback(Callable.From(() => FlipIn(card, rarity, sounds.ChimePitches[order % sounds.ChimePitches.Count])));
            // レアリティが高いカードの後は少し間を置いて、余韻を見せる
            _revealTween.TweenInterval(RevealInterval + (rarity >= ResearchRarity.Epic ? 0.18f : 0f));
        }
        _revealTween.TweenCallback(Callable.From(() => HintLabel.Visible = false));
    }

    /// <summary>
    /// カードを1枚めくる（レアリティが高いほど派手にする）
    /// </summary>
    private void FlipIn(ResearchCardPanel card, ResearchRarity rarity, float chimePitch)
    {
        if (!card.Reveal(flip: true))
        {
            return;
        }
        // めくるたびに主和音を駆け上がって、期待感を煽る
        FlipSound.PitchScale = chimePitch;
        FlipSound.Play();
        if (rarity >= ResearchRarity.Legendary)
        {
            LegendSound.Play();
            Shake(14f, 0.3f);
            Flash.Color = new Color(ResearchCardStyle.RarityColor(rarity), 0.45f);
            CreateTween().TweenProperty(Flash, "color:a", 0f, 0.35f);
        }
        else if (rarity >= ResearchRarity.Epic)
        {
            RareSound.Play();
            Shake(6f, 0.2f);
        }
    }

    /// <summary>
    /// 演出を飛ばして、すべてのカードをめくった状態にする
    /// </summary>
    private void FinishReveal()
    {
        _revealTween?.Kill();
        _revealTween = null;
        HintLabel.Visible = false;
        foreach ((ResearchCardPanel card, _) in _cards)
        {
            card.Reveal(flip: false);
        }
    }

    /// <summary>
    /// Auto モードが選んだカードを目立たせ、ほかのカードを暗くする
    /// </summary>
    private void ShowPicked(int index, string title)
    {
        FinishReveal();
        TitleLabel.Text = title;
        Punch(TitleLabel, 1.2f);
        SubLabel.Visible = false;
        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].Card.Settle(picked: i == index);
        }
    }

    // ---------------------------------------------------------------- 共通

    /// <summary>
    /// 画面全体を揺らす
    /// </summary>
    private void Shake(float strength, float duration)
    {
        _shakeTween?.Kill();
        _shakeTween = CreateTween();
        _shakeTween.TweenMethod(Callable.From<float>(t =>
        {
            float s = strength * (1f - t);
            Root.Position = new Vector2((float)GD.RandRange(-s, s), (float)GD.RandRange(-s, s));
        }), 0f, 1f, duration);
        _shakeTween.TweenCallback(Callable.From(() => Root.Position = Vector2.Zero));
    }

    /// <summary>
    /// 大きくしてから元に戻す
    /// </summary>
    private void Punch(Control target, float scale)
    {
        target.PivotOffset = target.Size / 2f;
        target.Scale = Vector2.One * scale;
        CreateTween().TweenProperty(target, "scale", Vector2.One, 0.35f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
    }

    private void Close()
    {
        _charging = false;
        _revealTween?.Kill();
        _shakeTween?.Kill();
        KillLoops();
        SetProcess(false);
        ClearCards();
        Converge.Emitting = false;
        Root.Position = Vector2.Zero;
        Root.Visible = false;
    }

    private void KillLoops()
    {
        foreach (Tween tween in _loops)
        {
            tween.Kill();
        }
        _loops.Clear();
    }

    private void ClearCards()
    {
        _cards.Clear();
        foreach (Node child in CardList.GetChildren())
        {
            CardList.RemoveChild(child);
            child.QueueFree();
        }
    }

    public void OnExitTree()
    {
        Overlay.GuiInput -= OnOverlayInput;
        ResearchUIBinding.Dispose();
        ((IDisposable)ResearchUILogic).Dispose();
    }
}
