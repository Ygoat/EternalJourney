namespace EternalJourney.Navigator;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Cores.Models.Navigators;
using EternalJourney.Navigator.State;
using Godot;

/// <summary>
/// 指揮官用AIの案内インターフェース
/// </summary>
public interface INavigatorGuide : IControl
{
    /// <summary>
    /// 選択画面の案内をする
    /// </summary>
    void Guide(NavigatorGuidance guidance);

    /// <summary>
    /// 案内を終える
    /// </summary>
    void Dismiss();
}

/// <summary>
/// 選択画面の上部に出る、指揮官用AIの案内（どの選択画面でも同じ場所に出す）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class NavigatorGuide : Control, INavigatorGuide
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public INavigatorGuideLogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 現れる・去るのにかける時間（秒）
    /// </summary>
    [Export]
    public float Fade { get; set; } = 0.3f;

    /// <summary>
    /// 1文字を出す時間（秒）
    /// </summary>
    [Export]
    public float CharTime { get; set; } = 0.025f;
    #endregion Exports

    #region Nodes
    [Node]
    public INavigatorScreen Screen { get; set; } = default!;

    [Node]
    public ILabel NameLabel { get; set; } = default!;

    [Node]
    public Label LineLabel { get; set; } = default!;
    #endregion Nodes

    private Tween? _appearTween;
    private Tween? _lineTween;

    public void Setup()
    {
        Logic = new NavigatorGuideLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(new Random());
        Binding
            .OnOutput((in NavigatorGuideLogic.Output.Appeared _) => Appear())
            .OnOutput((in NavigatorGuideLogic.Output.Spoken output) => ShowLine(output.Name, output.Line))
            .OnOutput((in NavigatorGuideLogic.Output.Left _) => Leave());
        Hide();
        Logic.Start<NavigatorGuideState.Away>();
    }

    /// <inheritdoc/>
    public void Guide(NavigatorGuidance guidance) => Logic.Input(new NavigatorGuideLogic.Input.Guide(guidance));

    /// <inheritdoc/>
    public void Dismiss() => Logic.Input(new NavigatorGuideLogic.Input.Dismiss());

    private void Appear()
    {
        _appearTween?.Kill();
        Show();
        Modulate = Colors.Transparent;
        _appearTween = CreateTween();
        _appearTween.TweenProperty(this, "modulate", Colors.White, Fade);
        Screen.PowerOn();
    }

    /// <summary>
    /// 現れたときと逆に消える（映像が乱れて画面が閉じ、枠ごと薄れる）。出撃ムービーの始まりに重なるので、Game ではムービーより手前に置く
    /// </summary>
    private void Leave()
    {
        Screen.Jolt();
        Screen.PowerOff();
        _appearTween?.Kill();
        _appearTween = CreateTween();
        _appearTween.TweenProperty(this, "modulate", Colors.Transparent, Fade).SetDelay(Mathf.Max(0f, Screen.PowerTime - Fade * 0.5f));
        _appearTween.TweenCallback(Callable.From(Hide));
    }

    /// <summary>
    /// 言葉を1文字ずつ出す
    /// </summary>
    private void ShowLine(string name, string line)
    {
        NameLabel.Text = name;
        LineLabel.Text = line;
        LineLabel.VisibleRatio = 0f;
        Screen.Jolt();
        _lineTween?.Kill();
        _lineTween = CreateTween();
        _lineTween.TweenProperty(LineLabel, "visible_ratio", 1f, line.Length * CharTime);
    }

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
