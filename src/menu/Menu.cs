namespace EternalJourney.Menu;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Menu.State;
using EternalJourney.TitleDemo;
using Godot;

/// <summary>
/// メニューインターフェース
/// </summary>
public interface IMenu : IControl
{
    /// <summary>
    /// スタートゲームイベント
    /// </summary>
    public event Menu.StartGameEventHandler StartGame;

    /// <summary>
    /// 前回の構成ですぐに出撃するイベント
    /// </summary>
    public event Menu.QuickStartEventHandler QuickStart;

    /// <summary>
    /// デバッグモードでゲームスタートするイベント
    /// </summary>
    public event Menu.StartDebugGameEventHandler StartDebugGame;
}

/// <summary>
/// タイトル画面。演出の順番は MenuLogic が決め、ここではフェードなどの動きだけを付ける
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Menu : Control, IMenu
{
    public override void _Notification(int what) => this.Notify(what);

    #region Signals
    /// <summary>
    /// スタートゲームイベントシグナル
    /// </summary>
    [Signal]
    public delegate void StartGameEventHandler();

    /// <summary>
    /// 前回の構成ですぐに出撃するシグナル
    /// </summary>
    [Signal]
    public delegate void QuickStartEventHandler();

    /// <summary>
    /// デバッグモードゲームスタートシグナル
    /// </summary>
    [Signal]
    public delegate void StartDebugGameEventHandler();
    #endregion Signals

    #region State
    public IMenuLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// ロゴのフェードイン時間（秒）
    /// </summary>
    [Export]
    public float LogoFadeDuration { get; set; } = 1.0f;

    /// <summary>
    /// ボタンのフェードイン時間（秒）
    /// </summary>
    [Export]
    public float ButtonsFadeDuration { get; set; } = 0.6f;

    /// <summary>
    /// フェードインしながら動かす距離（px）
    /// </summary>
    [Export]
    public float SlideDistance { get; set; } = 24f;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// ロゴ
    /// </summary>
    [Node]
    public Control Logo { get; set; } = default!;

    /// <summary>
    /// ボタン群
    /// </summary>
    [Node]
    public Control Buttons { get; set; } = default!;

    /// <summary>
    /// 背景のデモ戦闘
    /// </summary>
    [Node]
    public ITitleDemo TitleDemo { get; set; } = default!;

    /// <summary>
    /// スタートゲームボタン
    /// </summary>
    [Node]
    public IButton StartGameButton { get; set; } = default!;

    /// <summary>
    /// 前回の構成ですぐに出撃するボタン（まだ出撃していなければ出さない）
    /// </summary>
    [Node]
    public IButton QuickStartButton { get; set; } = default!;

    /// <summary>
    /// 格納庫を開くボタン
    /// </summary>
    [Node]
    public IButton HangarButton { get; set; } = default!;

    /// <summary>
    /// 図鑑と実績を開くボタン
    /// </summary>
    [Node]
    public IButton CodexButton { get; set; } = default!;

    /// <summary>
    /// 受け取れる実績の知らせ
    /// </summary>
    [Node]
    public ILabel ClaimableLabel { get; set; } = default!;

    /// <summary>
    /// 持っているコア
    /// </summary>
    [Node]
    public ILabel CoresLabel { get; set; } = default!;

    /// <summary>
    /// 前回の構成の要約
    /// </summary>
    [Node]
    public ILabel LoadoutLabel { get; set; } = default!;

    /// <summary>
    /// 自己ベスト
    /// </summary>
    [Node]
    public ILabel RecordLabel { get; set; } = default!;

    /// <summary>
    /// デバッグボタン
    /// </summary>
    [Node]
    public IButton DebugButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());

    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    /// <summary>
    /// 進み具合リポジトリ
    /// </summary>
    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    /// <summary>
    /// シーン上のロゴ・ボタンの位置（スライドの基準）
    /// </summary>
    private Vector2 _logoHome;

    private Vector2 _buttonsHome;

    private Tween? _tween;

    public void Setup()
    {
        Logic = new MenuLogic();
        Binding = Logic.Bind();
    }

    public void OnReady()
    {
        _logoHome = Logo.Position;
        _buttonsHome = Buttons.Position;
        StartGameButton.Pressed += OnStartGamePressed;
        QuickStartButton.Pressed += OnQuickStartPressed;
        HangarButton.Pressed += OnHangarPressed;
        CodexButton.Pressed += OnCodexPressed;
        DebugButton.Pressed += OnDebugButtonPressed;
    }

    public void OnResolved()
    {
        Logic.Set(SaveRepo);
        Logic.Set(AppRepo);
        Logic.Set(ProgressRepo);
        Binding
            .OnOutput((in MenuLogic.Output.ShowLastPlay output) =>
            {
                QuickStartButton.Visible = output.CanQuickStart;
                LoadoutLabel.Visible = output.CanQuickStart;
                LoadoutLabel.Text = output.LoadoutText;
                RecordLabel.Text = output.RecordText;
            })
            .OnOutput((in MenuLogic.Output.CoresChanged output) => CoresLabel.Text = output.Text)
            .OnOutput((in MenuLogic.Output.ClaimableChanged output) => ClaimableLabel.Text = output.Text)
            .OnOutput((in MenuLogic.Output.Reset _) =>
            {
                _tween?.Kill();
                Logo.Modulate = Transparent;
                Buttons.Modulate = Transparent;
                Buttons.Visible = false;
                TitleDemo.Stop();
            })
            .OnOutput((in MenuLogic.Output.FadeInLogo _) =>
                FadeIn(Logo, _logoHome, -SlideDistance, LogoFadeDuration,
                    () => Logic.Input(new MenuLogic.Input.LogoShown())))
            .OnOutput((in MenuLogic.Output.FadeInButtons _) =>
            {
                Buttons.Visible = true;
                FadeIn(Buttons, _buttonsHome, SlideDistance, ButtonsFadeDuration,
                    () => Logic.Input(new MenuLogic.Input.ButtonsShown()));
            })
            .OnOutput((in MenuLogic.Output.ShowAllNow _) =>
            {
                _tween?.Kill();
                Logo.Position = _logoHome;
                Logo.Modulate = Colors.White;
                Buttons.Visible = true;
                Buttons.Position = _buttonsHome;
                Buttons.Modulate = Colors.White;
            })
            .OnOutput((in MenuLogic.Output.StartDemo _) => TitleDemo.Begin());

        Logic.Start<MenuState.Inactive>();
        // 表示・非表示の切り替えで演出を始める／止める（Start より前に Input しないよう、ここで購読する）
        VisibilityChanged += OnVisibilityChanged;
        if (IsVisibleInTree())
        {
            Logic.Input(new MenuLogic.Input.Shown());
        }
    }

    private static readonly Color Transparent = new(1f, 1f, 1f, 0f);

    /// <summary>
    /// ずらした位置から元の位置へ動かしながらフェードインする
    /// </summary>
    private void FadeIn(Control target, Vector2 home, float offsetY, float duration, Action finished)
    {
        _tween?.Kill();
        target.Position = home + new Vector2(0f, offsetY);
        target.Modulate = Transparent;
        _tween = CreateTween().SetParallel();
        _tween.TweenProperty(target, "modulate:a", 1f, duration);
        _tween.TweenProperty(target, "position", home, duration)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        _tween.Chain().TweenCallback(Callable.From(finished));
    }

    private void OnVisibilityChanged()
    {
        if (Visible)
        {
            Logic.Input(new MenuLogic.Input.Shown());
        }
        else
        {
            Logic.Input(new MenuLogic.Input.Hidden());
        }
    }

    /// <summary>
    /// 演出中に画面をタップしたら飛ばす（ボタンが受けたクリックはここに来ない）
    /// </summary>
    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true })
        {
            Logic.Input(new MenuLogic.Input.Skip());
        }
    }

    /// <summary>
    /// スタートボタン押下イベントファンクション
    /// </summary>
    public void OnStartGamePressed()
    {
        EmitSignal(SignalName.StartGame);
    }

    /// <summary>
    /// 前回の構成で出撃するボタン押下イベントファンクション
    /// </summary>
    public void OnQuickStartPressed()
    {
        EmitSignal(SignalName.QuickStart);
    }

    private void OnHangarPressed() => Logic.Input(new MenuLogic.Input.HangarPressed());

    private void OnCodexPressed() => Logic.Input(new MenuLogic.Input.CodexPressed());

    /// <summary>
    /// デバッグボタン押下イベントファンクション
    /// </summary>
    public void OnDebugButtonPressed()
    {
        EmitSignal(SignalName.StartDebugGame);
    }

    public void OnExitTree()
    {
        VisibilityChanged -= OnVisibilityChanged;
        StartGameButton.Pressed -= OnStartGamePressed;
        QuickStartButton.Pressed -= OnQuickStartPressed;
        HangarButton.Pressed -= OnHangarPressed;
        CodexButton.Pressed -= OnCodexPressed;
        DebugButton.Pressed -= OnDebugButtonPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
