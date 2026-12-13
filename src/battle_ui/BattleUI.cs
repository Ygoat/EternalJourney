namespace EternalJourney.BattleUI;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.LogicBlocks;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleUI.State;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.ResearchUI;
using EternalJourney.Game.Domain;
using EternalJourney.SkillButton;
using EternalJourney.Skills;
using Godot;

/// <summary>
/// バトルUIインターフェース
/// </summary>
public interface IBattleUI : IControl
{
    public float Count { get; }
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

    /// <summary>取得済み研究カード一覧</summary>
    [Node]
    public IVBoxContainer AcquiredCardList { get; set; } = default!;

    /// <summary>取得済みカード一覧の文字サイズ</summary>
    private const int ACQUIRED_FONT_SIZE = 22;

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
    /// Auto / Manual 切り替えトグル
    /// </summary>
    [Node]
    public ICheckButton AutoToggle { get; set; } = default!;

    /// <summary>
    /// メニューボタン（押すとバトルメニューを開く）
    /// </summary>
    [Node]
    public IButton MenuButton { get; set; } = default!;

    /// <summary>バトルUIロジック</summary>
    public IBattleUILogic BattleUILogic { get; set; } = default!;

    /// <summary>バトルUIバインド</summary>
    public LogicBlock.Binding BattleUIBinding { get; set; } = default!;

    public float Count { get; set; } = default!;

    private Dictionary<SkillType, ISkillNode> _skills = default!;

    public ISkillNode GetSkill(SkillType type) => _skills[type];

    /// <summary>バトルリポジトリ</summary>
    [Dependency] public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    /// <summary>ゲームリポジトリ</summary>
    [Dependency] public IGameRepo GameRepo => this.DependOn<IGameRepo>();

    public void Initialize()
    {
        _skills = new Dictionary<SkillType, ISkillNode>();
        foreach (var type in SkillRegistry.SelectableSkills)
            _skills[type] = SkillRegistry.CreateNode(type);
        _skills[SkillType.Heal] = SkillRegistry.CreateNode(SkillType.Heal);
        _skills[SkillType.Regen] = SkillRegistry.CreateNode(SkillType.Regen);
    }

    public void OnReady()
    {
        ZIndex = 100;
        foreach (var skill in _skills.Values)
            AddChild((Node)skill);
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
        BattleUILogic.Set<IBattleUI>(this);
        BattleUIBinding = BattleUILogic.Bind();
        BattleUIBinding
            .OnOutput((in BattleUILogic.Output.ScoreChanged output) =>
            {
                SetScoreLabel(output.CurrentScore);
            })
            .OnOutput((in BattleUILogic.Output.ScrapChanged output) =>
            {
                SetScrapLabel(output.CurrentScrap);
            })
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
                Count = 0;
                SetPhysicsProcess(true);
            })
            .OnOutput((in BattleUILogic.Output.ActivateSkill output) =>
            {
                ISkillButton[] slots = { SkillButton1, SkillButton2, SkillButton3, SkillButton4 };
                slots[output.Index].Press();
            })
            .OnOutput((in BattleUILogic.Output.SpSkillNameChanged output) =>
            {
                SPButton.Text = output.Name;
                SPButton.Icon = GD.Load<Texture2D>(output.IconPath);
            })
            .OnOutput((in BattleUILogic.Output.TikCount _) =>
            {
                Count++;
                TimerLabel.Text = $"Time: {Count}";
            })
            .OnOutput((in BattleUILogic.Output.SpPercentChanged output) =>
            {
                SPBar.Value = output.Ratio;
                SPLabel.Text = output.Text;
                SPButton.Disabled = !output.Ready;
                SetSpReadyPulse(output.Ready);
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
                SetAcquiredCards(output.Rows);
            });
        SPButton.Pressed += OnSPButtonPressed;
        AutoToggle.Toggled += OnAutoToggled;
        MenuButton.Pressed += OnMenuPressed;
        SPButton.Disabled = true;
        BattleUILogic.Start<BattleUIState.InActive>();
    }

    public void OnPhysicsProcess(double delta)
    {
        BattleUILogic.Input(new BattleUILogic.Input.PhysicsProcess());
    }

    public void SetScrapLabel(int scrap)
    {
        ScrapLabel.Text = $"Scrap: {scrap}";
    }

    /// <summary>
    /// 取得済み研究カード一覧を作り直す
    /// </summary>
    public void SetAcquiredCards(IReadOnlyList<BattleUILogic.AcquiredCardRow> rows)
    {
        foreach (Node child in AcquiredCardList.GetChildren())
        {
            AcquiredCardList.RemoveChild(child);
            child.QueueFree();
        }
        foreach (BattleUILogic.AcquiredCardRow row in rows)
        {
            var label = new Label
            {
                Text = row.Text,
                Modulate = ResearchCardStyle.RarityColor(row.Rarity),
                MouseFilter = MouseFilterEnum.Ignore,
            };
            label.AddThemeFontSizeOverride("font_size", ACQUIRED_FONT_SIZE);
            AcquiredCardList.AddChild(label);
        }
    }

    public void SetScoreLabel(int score)
    {
        ScoreLabel.Text = $"Score: {score}";
    }

    /// <summary>
    /// SP が満タンの間、SP ゲージとボタンを点滅させて知らせる
    /// </summary>
    private void SetSpReadyPulse(bool ready)
    {
        if (ready == (_spPulse != null))
        {
            return;
        }
        if (!ready)
        {
            _spPulse?.Kill();
            _spPulse = null;
            SPBar.Modulate = Colors.White;
            SPButton.Modulate = Colors.White;
            return;
        }
        _spPulse = CreateTween().SetLoops();
        _spPulse.TweenMethod(Callable.From<float>(v =>
        {
            var c = new Color(1f + 0.6f * v, 1f + 0.6f * v, 1f + 0.3f * v);
            SPBar.Modulate = c;
            SPButton.Modulate = c;
        }), 0f, 1f, 0.4f);
        _spPulse.TweenMethod(Callable.From<float>(v =>
        {
            var c = new Color(1f + 0.6f * v, 1f + 0.6f * v, 1f + 0.3f * v);
            SPBar.Modulate = c;
            SPButton.Modulate = c;
        }), 1f, 0f, 0.4f);
    }

    /// <summary>
    /// SP 満タンの点滅（満タンでない間は null）
    /// </summary>
    private Tween? _spPulse;

    private void OnSPButtonPressed() =>
        BattleUILogic.Input(new BattleUILogic.Input.SPButtonPressed());

    private void OnAutoToggled(bool enabled) =>
        BattleUILogic.Input(new BattleUILogic.Input.AutoToggled(enabled));

    private void OnMenuPressed() => BattleUILogic.Input(new BattleUILogic.Input.MenuPressed());

    private void OnGameOver()
    {
        SetPhysicsProcess(false);
    }

    public void OnExitTree()
    {
        AutoToggle.Toggled -= OnAutoToggled;
        MenuButton.Pressed -= OnMenuPressed;
        BattleUIBinding.Dispose();
        ((System.IDisposable)BattleUILogic).Dispose();
    }
}
