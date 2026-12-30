namespace EternalJourney.Navigator;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Navigator.State;
using Godot;

/// <summary>
/// 指揮官用AIの戦闘中の通信インターフェース
/// </summary>
public interface INavigatorTalk : IControl
{
}

/// <summary>
/// 指揮官用AIの戦闘中の通信（顔と短い1文。いつ何を言うかは NavigatorTalkLogic が決める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class NavigatorTalk : Control, INavigatorTalk
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public INavigatorTalkLogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 出る・消えるのにかける時間（秒）
    /// </summary>
    [Export]
    public float Fade { get; set; } = 0.2f;

    /// <summary>
    /// 出るときに滑り込む距離（px）
    /// </summary>
    [Export]
    public float SlideDistance { get; set; } = 32f;
    #endregion Exports

    #region Nodes
    [Node]
    public Control Bubble { get; set; } = default!;

    [Node]
    public INavigatorScreen Screen { get; set; } = default!;

    [Node]
    public ILabel NameLabel { get; set; } = default!;

    [Node]
    public ILabel LineLabel { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    /// <summary>
    /// シーン上の位置（滑り込みの基準）
    /// </summary>
    private Vector2 _home;

    private Tween? _tween;

    public void Setup()
    {
        Logic = new NavigatorTalkLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Logic.Set(new Random());
        Binding
            .OnOutput((in NavigatorTalkLogic.Output.Spoken output) => ShowLine(output.Name, output.Line))
            .OnOutput((in NavigatorTalkLogic.Output.Finished _) => HideLine());
        _home = Bubble.Position;
        Bubble.Hide();
        Logic.Start<NavigatorTalkState.Quiet>();
        SetProcess(true);
    }

    public void OnProcess(double delta) => Logic.Input(new NavigatorTalkLogic.Input.Tick((float)delta));

    private void ShowLine(string name, string line)
    {
        NameLabel.Text = name;
        LineLabel.Text = line;
        _tween?.Kill();
        Bubble.Position = _home - new Vector2(SlideDistance, 0f);
        Bubble.Modulate = Colors.Transparent;
        Bubble.Show();
        Screen.PowerOn();
        Screen.Jolt();
        _tween = CreateTween().SetParallel();
        _tween.TweenProperty(Bubble, "modulate", Colors.White, Fade);
        _tween.TweenProperty(Bubble, "position", _home, Fade)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    /// <summary>
    /// 現れたときと逆に消える（映像が乱れて画面が閉じ、来た方へ滑り出る）
    /// </summary>
    private void HideLine()
    {
        Screen.Jolt();
        Screen.PowerOff();
        // 画面が横線まで閉じてから、枠ごと去る
        float wait = Mathf.Max(0f, Screen.PowerTime - Fade * 0.5f);
        _tween?.Kill();
        _tween = CreateTween().SetParallel();
        _tween.TweenProperty(Bubble, "modulate", Colors.Transparent, Fade).SetDelay(wait);
        _tween.TweenProperty(Bubble, "position", _home - new Vector2(SlideDistance, 0f), Fade).SetDelay(wait)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        _tween.Chain().TweenCallback(Callable.From(Bubble.Hide));
    }

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
