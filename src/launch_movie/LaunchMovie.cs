namespace EternalJourney.LaunchMovie;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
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
    /// ムービーを流す。終わると IGameRepo.LaunchFinished で知らせる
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
    #endregion State

    #region Exports
    /// <summary>
    /// 上下の黒帯と文字が出入りする時間（秒）
    /// </summary>
    [Export]
    public float CaptionFade { get; set; } = 0.5f;
    #endregion Exports

    #region Nodes
    [Node]
    public SubViewport View { get; set; } = default!;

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
    #endregion Dependencies

    public void Setup()
    {
        Logic = new LaunchMovieLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(GameRepo);
        Binding
            .OnOutput((in LaunchMovieLogic.Output.Opened output) => Open(output.Scene))
            .OnOutput((in LaunchMovieLogic.Output.Advanced output) => Advance(output.Time))
            .OnOutput((in LaunchMovieLogic.Output.OpacityChanged output) =>
            {
                Modulate = new Color(1f, 1f, 1f, output.Opacity);
                // 溶けていく間は、下のバトルの操作を邪魔しない
                MouseFilter = output.Opacity < 1f ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
                EngineSound.VolumeDb = Mathf.LinearToDb(Mathf.Max(0.001f, output.Opacity)) - 6f;
            })
            .OnOutput((in LaunchMovieLogic.Output.Closed _) => Close());
        SetProcess(false);
        Hide();
        Logic.Start<LaunchMovieState.Idle>();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void Play(LaunchScene scene) => Logic.Input(new LaunchMovieLogic.Input.Play(scene, LaunchPlan.DURATION));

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

    private void Open(LaunchScene scene)
    {
        _stage = new LaunchStage();
        View.AddChild(_stage);
        _stage.Build(scene);
        View.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        PlaceLabel.Text = _stage.Look.Title;
        EngineSound.Play();
        IgnitionSound.Play();
        Show();
        SetProcess(true);
    }

    private void Advance(float time)
    {
        _stage?.Animate(time);
        // 帯と文字は初めに現れ、上昇に入ると消える（最後はバトルの画面と同じ眺めにする）
        float shown = Mathf.Min(time / CaptionFade, (LaunchPlan.ASCENT_START + CaptionFade - time) / CaptionFade);
        shown = Mathf.Clamp(shown, 0f, 1f);
        Captions.Modulate = new Color(1f, 1f, 1f, shown);
        TopBand.Position = new Vector2(0f, Mathf.Round((shown - 1f) * TopBand.Size.Y / 2f) * 2f);
        BottomBand.Position = new Vector2(0f, Size.Y - Mathf.Round(shown * BottomBand.Size.Y / 2f) * 2f);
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
