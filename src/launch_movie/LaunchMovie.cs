namespace EternalJourney.LaunchMovie;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Launch;
using EternalJourney.Game.Domain;
using EternalJourney.LaunchMovie.State;
using Godot;

/// <summary>
/// 出撃ムービーインターフェース
/// </summary>
public interface ILaunchMovie : IControl
{
    /// <summary>
    /// ムービーを流す。終わると IGameRepo.LaunchFinished（不時着なら CrashFinished）で知らせる
    /// </summary>
    void Play(LaunchScene scene);
}

/// <summary>
/// 出撃ムービー。低い解像度の立体を拡大して、ドット絵の画面に揃える。舞台は再生のたびに作り、終わったら片付ける
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class LaunchMovie : Control, ILaunchMovie
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ILaunchMovieLogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    private LaunchStage? _stage;
    private float _engine;
    private float _opacity = 1f;
    private bool _ignited;
    #endregion State

    #region Exports
    /// <summary>
    /// 上下の黒帯と文字が出入りする時間（秒）
    /// </summary>
    [Export]
    public float CaptionFade { get; set; } = 0.5f;

    /// <summary>
    /// 不時着のムービーが、黒い画面から明ける時間（秒）
    /// </summary>
    [Export]
    public float FadeInDuration { get; set; } = 0.6f;

    /// <summary>
    /// エンジン音のいちばん大きいときの音量（dB）
    /// </summary>
    [Export]
    public float EngineVolumeDb { get; set; } = -3f;
    #endregion Exports

    #region Nodes
    [Node]
    public SubViewport View { get; set; } = default!;

    /// <summary>
    /// 不時着の始まりに、画面を覆う黒
    /// </summary>
    [Node]
    public ColorRect Fade { get; set; } = default!;

    [Node]
    public ColorRect TopBand { get; set; } = default!;

    [Node]
    public ColorRect BottomBand { get; set; } = default!;

    [Node]
    public Control Captions { get; set; } = default!;

    [Node]
    public Label PlaceLabel { get; set; } = default!;

    [Node]
    public AudioStreamPlayer EngineSound { get; set; } = default!;

    [Node]
    public AudioStreamPlayer IgnitionSound { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IGameRepo GameRepo => this.DependOn<IGameRepo>(() => new GameRepo());

    /// <summary>
    /// 進み具合リポジトリ
    /// </summary>
    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    public void Setup()
    {
        Logic = new LaunchMovieLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(GameRepo);
        Logic.Set(ProgressRepo);
        Binding
            .OnOutput((in LaunchMovieLogic.Output.Opened output) => Open(output.Scene, output.ShipModelPath))
            .OnOutput((in LaunchMovieLogic.Output.Advanced output) => Advance(output.Time))
            .OnOutput((in LaunchMovieLogic.Output.OpacityChanged output) =>
            {
                Modulate = new Color(1f, 1f, 1f, output.Opacity);
                // 溶けていく間は、下のバトルの操作を邪魔しない
                MouseFilter = output.Opacity < 1f ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
                _opacity = output.Opacity;
                UpdateEngineSound();
            })
            .OnOutput((in LaunchMovieLogic.Output.Closed _) => Close());
        SetProcess(false);
        Hide();
        Logic.Start<LaunchMovieState.Idle>();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void Play(LaunchScene scene) => Logic.Input(new LaunchMovieLogic.Input.Play(scene, LaunchPlan.Of(scene).Duration));

    public void OnProcess(double delta) => Logic.Input(new LaunchMovieLogic.Input.Process((float)delta));

    /// <summary>
    /// 画面のどこを押しても飛ばせる
    /// </summary>
    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            AcceptEvent();
            Logic.Input(new LaunchMovieLogic.Input.Skip());
        }
    }

    private void Open(LaunchScene scene, string shipModelPath)
    {
        _stage = new LaunchStage();
        View.AddChild(_stage);
        _stage.Build(scene, shipModelPath);
        View.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        PlaceLabel.Text = _stage.Look.Title;
        _ignited = false;
        EngineSound.Play();
        Show();
        SetProcess(true);
    }

    private void Advance(float time)
    {
        if (_stage != null)
        {
            _stage.Animate(time);
            _engine = _stage.Plan.EngineAt(time);
            UpdateEngineSound();
            // 点火（不時着では地面に落ちた）の瞬間に爆発音を重ねる
            if (!_ignited && time >= _stage.Plan.IgnitionTime)
            {
                _ignited = true;
                IgnitionSound.Play();
            }
        }
        // 帯と文字は初めに現れ、上昇に入ると消える（最後はバトルの画面と同じ眺めにする）。不時着では最後まで残す
        float end = _stage?.Plan.CaptionEnd ?? LaunchPlan.ASCENT_START;
        float shown = Mathf.Min(time / CaptionFade, (end + CaptionFade - time) / CaptionFade);
        shown = Mathf.Clamp(shown, 0f, 1f);
        Captions.Modulate = new Color(1f, 1f, 1f, shown);
        // 暗くなって終わったバトルの画面から、明けるように始める
        Fade.Color = new Color(0f, 0f, 0f, _stage?.Plan.IsCrash == true ? Mathf.Clamp(1f - time / FadeInDuration, 0f, 1f) : 0f);
        TopBand.Position = new Vector2(0f, Mathf.Round((shown - 1f) * TopBand.Size.Y / 2f) * 2f);
        BottomBand.Position = new Vector2(0f, Size.Y - Mathf.Round(shown * BottomBand.Size.Y / 2f) * 2f);
    }

    /// <summary>
    /// 噴射が強いほど、大きく高くうならせる
    /// </summary>
    private void UpdateEngineSound()
    {
        EngineSound.VolumeDb = EngineVolumeDb + Mathf.LinearToDb(Mathf.Max(0.001f, _engine * _opacity));
        EngineSound.PitchScale = 0.85f + 0.2f * _engine;
    }

    private void Close()
    {
        SetProcess(false);
        Hide();
        EngineSound.Stop();
        View.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        _stage?.QueueFree();
        _stage = null;
    }

    public void OnExitTree()
    {
        Binding.Dispose();
        ((System.IDisposable)Logic).Dispose();
    }
}
