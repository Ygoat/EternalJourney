namespace EternalJourney.BattleUI;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleUI.State;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Game.Domain;
using EternalJourney.InfoPanel;
using EternalJourney.SkillButton;
using EternalJourney.Skills;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// バトルUIインターフェース
/// </summary>
public interface IBattleUI : IControl
{
    public ISkillButton SkillButton1 { get; }
    public ISkillButton SkillButton2 { get; }
    public ISkillButton SkillButton3 { get; }
    public ISkillButton SkillButton4 { get; }
    ISkillNode GetSkill(SkillType type);
}

/// <summary>
/// バトルUIクラス
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BattleUI : Control, IBattleUI
{
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>タイマーラベル</summary>
    [Node]
    public ILabel TimerLabel { get; set; } = default!;

    /// <summary>スコアラベル</summary>
    [Node]
    public ILabel ScoreLabel { get; set; } = default!;

    /// <summary>スクラップラベル</summary>
    [Node]
    public ILabel ScrapLabel { get; set; } = default!;

    /// <summary>1分間に積み上げたダメージと DPS のカウンター（ボスの耐久ゲージの上）</summary>
    [Node]
    public IDamageCounter DamageCounter { get; set; } = default!;

    /// <summary>取得した研究カードのアイコン（画面の左に並べる）</summary>
    [Node]
    public IAcquiredIcons AcquiredIcons { get; set; } = default!;

    /// <summary>
    /// 取得した研究カードの説明の吹き出し
    /// </summary>
    [Node]
    public IInfoPopup AcquiredDetail { get; set; } = default!;

    [Node]
    public HoverFade IconsFade { get; set; } = default!;

    [Node]
    public HoverFade SkillsFade { get; set; } = default!;

    [Node]
    public HoverFade GaugesFade { get; set; } = default!;

    [Node]
    public HoverFade BossFade { get; set; } = default!;

    [Node]
    public HoverFade ScoreFade { get; set; } = default!;

    [Node]
    public HoverFade MenuFade { get; set; } = default!;

    /// <summary>スキルボタン1</summary>
    [Node]
    public ISkillButton SkillButton1 { get; set; } = default!;

    /// <summary>スキルボタン2</summary>
    [Node]
    public ISkillButton SkillButton2 { get; set; } = default!;

    /// <summary>スキルボタン3</summary>
    [Node]
    public ISkillButton SkillButton3 { get; set; } = default!;

    /// <summary>スキルボタン4</summary>
    [Node]
    public ISkillButton SkillButton4 { get; set; } = default!;

    /// <summary>残存HPゲージ</summary>
    [Node]
    public ITextureProgressBar HPBar { get; set; } = default!;

    /// <summary>
    /// 残存SPゲージ
    /// </summary>
    [Node]
    public ITextureProgressBar SPBar { get; set; } = default!;

    /// <summary>
    /// HP ゲージの文字（HP 現在値 / 最大値）
    /// </summary>
    [Node]
    public ILabel HPLabel { get; set; } = default!;

    /// <summary>
    /// SP ゲージの文字（SP ○% / SP READY!）
    /// </summary>
    [Node]
    public ILabel SPLabel { get; set; } = default!;

    /// <summary>
    /// SPボタン（SPが一定以上で押せるようになる）
    /// </summary>
    [Node]
    public IButton SPButton { get; set; } = default!;

    /// <summary>
    /// SPボタンの中で、溜まった分だけ下から満ちる色
    /// </summary>
    [Node]
    public ColorRect SPFill { get; set; } = default!;

    /// <summary>
    /// SPスキルの絵
    /// </summary>
    [Node]
    public TextureRect SPIcon { get; set; } = default!;

    /// <summary>
    /// SPスキルの名前
    /// </summary>
    [Node]
    public ILabel SPNameLabel { get; set; } = default!;

    /// <summary>
    /// SP が満タンの間、ゲージに重ねる輝き
    /// </summary>
    [Node]
    public ShineFx SPBarShine { get; set; } = default!;

    /// <summary>
    /// SP が満タンの間、SPボタンに重ねる輝き
    /// </summary>
    [Node]
    public ShineFx SPButtonShine { get; set; } = default!;

    /// <summary>
    /// Auto / Manual 切り替えトグル
    /// </summary>
    [Node]
    public ICheckButton AutoToggle { get; set; } = default!;

    /// <summary>
    /// メニューボタン（押すとバトルメニューを開く）
    /// </summary>
    [Node]
    public IButton MenuButton { get; set; } = default!;

    /// <summary>
    /// 脅威レベルの表示
    /// </summary>
    [Node]
    public Label ThreatLabel { get; set; } = default!;

    /// <summary>
    /// ボスの耐久ゲージ（見出しごと）
    /// </summary>
    [Node]
    public Control BossBar { get; set; } = default!;

    [Node]
    public TextureProgressBar BossHPBar { get; set; } = default!;

    /// <summary>
    /// ボスの名前
    /// </summary>
    [Node]
    public ILabel BossLabel { get; set; } = default!;

    /// <summary>
    /// ボス接近の警告
    /// </summary>
    [Node]
    public Control WarningOverlay { get; set; } = default!;

    [Node]
    public ColorRect WarningTint { get; set; } = default!;

    [Node]
    public Control WarningBand { get; set; } = default!;

    [Node]
    public Label WarningTitle { get; set; } = default!;

    [Node]
    public Label WarningSubtitle { get; set; } = default!;

    [Node]
    public AudioStreamPlayer AlarmSound { get; set; } = default!;

    /// <summary>
    /// 警告を出している時間（秒）
    /// </summary>
    [Export]
    public float WarningDuration { get; set; } = 3f;

    /// <summary>
    /// 撃墜されたときに、表示が消えるまでの時間（秒）
    /// </summary>
    [Export]
    public float DismissDuration { get; set; } = 0.35f;

    /// <summary>
    /// 表示を消した後、下のボタンを押せないように覆う透明な板
    /// </summary>
    [Node]
    public IControl MouseShield { get; set; } = default!;

    /// <summary>バトルUIロジック</summary>
    public IBattleUILogic BattleUILogic { get; set; } = default!;

    /// <summary>バトルUIバインド</summary>
    public LogicBlock.Binding BattleUIBinding { get; set; } = default!;

    private Dictionary<SkillType, ISkillNode> _skills = default!;

    /// <summary>スキルのノード（選んだものだけを、使うときに作る）</summary>
    public ISkillNode GetSkill(SkillType type)
    {
        if (!_skills.TryGetValue(type, out ISkillNode? skill))
        {
            var node = new SkillNode { Definition = SkillCatalog.Get(type) };
            AddChild(node);
            _skills[type] = skill = node;
        }
        return skill;
    }

    /// <summary>バトルリポジトリ</summary>
    [Dependency] public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    /// <summary>ゲームリポジトリ</summary>
    [Dependency] public IGameRepo GameRepo => this.DependOn<IGameRepo>();

    /// <summary>セーブデータリポジトリ（Auto の状態を次のバトルへ引き継ぐ）</summary>
    [Dependency] public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());

    public void Initialize()
    {
        _skills = new Dictionary<SkillType, ISkillNode>();
    }

    public void OnReady()
    {
        ZIndex = 100;
    }

    public void Setup()
    {
        TimerLabel.Text = "Timer";
        ScoreLabel.Text = "Score";
        ScrapLabel.Text = "Scrap: 0";
        SetPhysicsProcess(false);
        BattleUILogic = new BattleUILogic();
    }

    public void OnResolved()
    {
        BattleUILogic.Set(BattleRepo);
        BattleUILogic.Set(GameRepo);
        BattleUILogic.Set(SaveRepo);
        BattleUILogic.Set<IBattleUI>(this);
        BattleUIBinding = BattleUILogic.Bind();
        BattleUIBinding
            .OnOutput((in BattleUILogic.Output.ScoreChanged output) =>
            {
                SetScoreLabel(output.Text);
            })
            .OnOutput((in BattleUILogic.Output.ScrapChanged output) =>
            {
                SetScrapLabel(output.Text);
            })
            .OnOutput((in BattleUILogic.Output.DamageChanged output) => DamageCounter.ShowDamage(output.Text, output.Level, output.Raised))
            .OnOutput((in BattleUILogic.Output.DpsChanged output) => DamageCounter.ShowDps(output.Text, output.Level, output.Raised))
            .OnOutput((in BattleUILogic.Output.DamageBonusShown output) => DamageCounter.ShowBonus(output.Damage, output.Score, output.Level))
            .OnOutput((in BattleUILogic.Output.ShipHpChanged output) =>
            {
                HPBar.Value = output.Ratio;
                HPLabel.Text = output.Text;
            })
            .OnOutput((in BattleUILogic.Output.GameOver _) =>
            {
                OnGameOver();
            })
            .OnOutput((in BattleUILogic.Output.ActivateBattleUI _) =>
            {
                SetPhysicsProcess(true);
            })
            .OnOutput((in BattleUILogic.Output.ActivateSkill output) =>
            {
                ISkillButton[] slots = { SkillButton1, SkillButton2, SkillButton3, SkillButton4 };
                slots[output.Index].Press();
            })
            .OnOutput((in BattleUILogic.Output.SpSkillChanged output) =>
            {
                SPNameLabel.Text = output.Name;
                SPIcon.Texture = GD.Load<Texture2D>(output.IconPath);
                SPIcon.Modulate = EffectColors.Of(output.Tone);
            })
            .OnOutput((in BattleUILogic.Output.TimeChanged output) => TimerLabel.Text = output.Text)
            .OnOutput((in BattleUILogic.Output.AutoModeChanged output) => AutoToggle.SetPressedNoSignal(output.Enabled))
            .OnOutput((in BattleUILogic.Output.SpPercentChanged output) =>
            {
                SPBar.Value = output.Ratio;
                SPFill.AnchorTop = 1f - output.Ratio;
                // 使えるようになったら、ボタン本来の色で見せる
                SPFill.Visible = !output.Ready;
                SPLabel.Text = output.Text;
                SPButton.Disabled = !output.Ready;
                SetSpShine(output.Ready);
            })
            .OnOutput((in BattleUILogic.Output.SkillCooldownChanged output) =>
            {
                foreach (ISkillButton button in new[] { SkillButton1, SkillButton2, SkillButton3, SkillButton4 })
                {
                    button.SetCooldownMultiplier(output.Multiplier);
                }
            })
            .OnOutput((in BattleUILogic.Output.AcquiredCardsChanged output) =>
            {
                _acquiredDetails = output.Details;
                AcquiredIcons.ShowCards(output.Cards);
            })
            .OnOutput((in BattleUILogic.Output.HudFadeChanged output) =>
            {
                foreach (HoverFade fade in new[] { IconsFade, SkillsFade, GaugesFade, BossFade, ScoreFade, MenuFade })
                {
                    fade.SetActive(output.Faded);
                }
                DamageCounter.SetFaded(output.Faded);
            })
            .OnOutput((in BattleUILogic.Output.ThreatChanged output) => ShowThreat(output.Text, output.Raised))
            .OnOutput((in BattleUILogic.Output.BossWarning output) =>
            {
                BossLabel.Text = output.BossName;
                PlayWarning(output.Title, output.Subtitle);
            })
            .OnOutput((in BattleUILogic.Output.BossHpChanged output) => ShowBossHp(output.Ratio))
            .OnOutput((in BattleUILogic.Output.BossCleared _) => HideBossBar())
            .OnOutput((in BattleUILogic.Output.Dismissed _) => Dismiss());
        SPButton.Pressed += OnSPButtonPressed;
        AcquiredIcons.Hovered += OnAcquiredHovered;
        AutoToggle.Toggled += OnAutoToggled;
        MenuButton.Pressed += OnMenuPressed;
        SPButton.Disabled = true;
        BattleUILogic.Start<BattleUIState.InActive>();
    }

    public void OnPhysicsProcess(double delta)
    {
        BattleUILogic.Input(new BattleUILogic.Input.PhysicsProcess((float)delta));
    }

    public void SetScrapLabel(string text)
    {
        ScrapLabel.Text = text;
        Pulse(GetNodeOrNull<Label>("%ScrapLabel"), new Color(1.6f, 1.4f, 0.6f));
    }

    /// <summary>
    /// 数値が変わった表示を一瞬光らせて少し大きくする（左端を軸にする）
    /// </summary>
    private static void Pulse(Label? label, Color flash)
    {
        if (label == null)
        {
            return;
        }
        if (label.HasMeta(PULSE_META) && label.GetMeta(PULSE_META).AsGodotObject() is Tween running && running.IsValid())
        {
            running.Kill();
        }
        label.PivotOffset = new Vector2(0f, label.Size.Y / 2f);
        label.Modulate = flash;
        label.Scale = Vector2.One * 1.12f;
        Tween tween = label.CreateTween().SetParallel();
        tween.TweenProperty(label, "modulate", Colors.White, 0.25f);
        tween.TweenProperty(label, "scale", Vector2.One, 0.2f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        label.SetMeta(PULSE_META, tween);
    }

    private static readonly StringName PULSE_META = "pulse_tween";

    public void SetScoreLabel(string text)
    {
        ScoreLabel.Text = text;
        Pulse(GetNodeOrNull<Label>("%ScoreLabel"), new Color(1.5f, 1.5f, 1.5f));
    }

    /// <summary>
    /// SP が満タンの間、SP ゲージとボタンを輝かせて知らせる
    /// </summary>
    private void SetSpShine(bool ready)
    {
        SPBarShine.SetActive(ready);
        SPButtonShine.SetActive(ready);
    }

    private void OnSPButtonPressed() =>
        BattleUILogic.Input(new BattleUILogic.Input.SPButtonPressed());

    private void OnAutoToggled(bool enabled) =>
        BattleUILogic.Input(new BattleUILogic.Input.AutoToggled(enabled));

    /// <summary>
    /// 脅威レベルを表示し、上がったときは赤く光らせて大きくする
    /// </summary>
    private void ShowThreat(string text, bool raised)
    {
        ThreatLabel.Text = text;
        if (!raised)
        {
            return;
        }
        ThreatLabel.PivotOffset = new Vector2(0f, ThreatLabel.Size.Y / 2f);
        ThreatLabel.Scale = Vector2.One * 1.5f;
        ThreatLabel.Modulate = new Color(1.6f, 0.5f, 0.4f);
        Tween tween = CreateTween().SetParallel();
        tween.TweenProperty(ThreatLabel, "scale", Vector2.One, 0.4f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(ThreatLabel, "modulate", Colors.White, 0.8f);
    }

    /// <summary>
    /// 画面を赤く脈打たせ、帯と「WARNING」を点滅させ、警報を鳴らす
    /// </summary>
    private void PlayWarning(string title, string subtitle)
    {
        WarningTitle.Text = title;
        WarningSubtitle.Text = subtitle;
        WarningOverlay.Visible = true;
        WarningOverlay.Modulate = Colors.White;
        WarningBand.PivotOffset = WarningBand.Size / 2f;
        WarningBand.Scale = new Vector2(1f, 0f);

        Tween band = CreateTween();
        band.TweenProperty(WarningBand, "scale", Vector2.One, 0.25f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);

        int pulses = Mathf.Max(1, Mathf.RoundToInt(WarningDuration));
        float pulse = WarningDuration / pulses;
        Tween tint = CreateTween();
        for (int i = 0; i < pulses; i++)
        {
            tint.TweenCallback(Callable.From(() => AlarmSound.Play()));
            tint.TweenProperty(WarningTint, "color:a", 0.3f, pulse * 0.35f);
            tint.TweenProperty(WarningTint, "color:a", 0f, pulse * 0.65f);
        }
        tint.TweenProperty(WarningOverlay, "modulate:a", 0f, 0.3f);
        tint.TweenCallback(Callable.From(() => WarningOverlay.Visible = false));

        Tween blink = CreateTween().SetLoops(pulses * 3);
        blink.TweenProperty(WarningTitle, "modulate:a", 0.25f, pulse / 6f);
        blink.TweenProperty(WarningTitle, "modulate:a", 1f, pulse / 6f);
    }

    private void ShowBossHp(float ratio)
    {
        if (!BossBar.Visible)
        {
            BossBar.Visible = true;
            BossBar.Modulate = new Color(1f, 1f, 1f, 0f);
            CreateTween().TweenProperty(BossBar, "modulate:a", 1f, 0.3f);
        }
        CreateTween().TweenProperty(BossHPBar, "value", ratio, 0.15f);
    }

    private void HideBossBar()
    {
        Tween tween = CreateTween();
        tween.TweenProperty(BossBar, "modulate:a", 0f, 0.5f);
        tween.TweenCallback(Callable.From(() => BossBar.Visible = false));
    }

    /// <summary>
    /// すべての表示を消し、ボタンも押せなくする（船が撃墜された）
    /// </summary>
    private void Dismiss()
    {
        AlarmSound.VolumeDb = -80f;
        MouseShield.Show();
        CreateTween().TweenProperty(this, "modulate:a", 0f, DismissDuration);
    }

    /// <summary>
    /// 取得した研究カードの説明（アイコンと同じ順）
    /// </summary>
    private IReadOnlyList<InfoEntry> _acquiredDetails = System.Array.Empty<InfoEntry>();

    /// <summary>
    /// マウスを乗せたアイコンの説明を出す
    /// </summary>
    private void OnAcquiredHovered(int? index)
    {
        if (index is int hovered)
        {
            AcquiredDetail.ShowFor(_acquiredDetails[hovered], AcquiredIcons.AreaOf(hovered));
        }
        else
        {
            AcquiredDetail.Hide();
        }
    }

    private void OnMenuPressed() => BattleUILogic.Input(new BattleUILogic.Input.MenuPressed());

    private void OnGameOver()
    {
        SetPhysicsProcess(false);
    }

    public void OnExitTree()
    {
        AcquiredIcons.Hovered -= OnAcquiredHovered;
        AutoToggle.Toggled -= OnAutoToggled;
        MenuButton.Pressed -= OnMenuPressed;
        BattleUIBinding.Dispose();
        ((System.IDisposable)BattleUILogic).Dispose();
    }
}
