namespace EternalJourney.BattleOpening;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleOpening.State;
using Godot;

/// <summary>
/// バトルの始まりの演出インターフェース
/// </summary>
public interface IBattleOpening : IControl
{
}

/// <summary>
/// バトルの始まりの演出（船が中央に着いたら文字を出す。いつ出すかは BattleOpeningLogic が決める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BattleOpening : Control, IBattleOpening
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IBattleOpeningLogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 文字が現れる・消えるのにかける時間（秒。表示時間に含む）
    /// </summary>
    [Export]
    public float Fade { get; set; } = 0.25f;
    #endregion Exports

    #region Nodes
    [Node]
    public Label TitleLabel { get; set; } = default!;

    [Node]
    public Control TitleBand { get; set; } = default!;

    [Node]
    public Control TitleBack { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    public void Setup()
    {
        Logic = new BattleOpeningLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Binding.OnOutput((in BattleOpeningLogic.Output.TitleShown output) => ShowTitle(output.Text, output.Duration));
        TitleBand.Hide();
        Logic.Start<BattleOpeningState.WaitingShip>();
        SetProcess(true);
    }

    public void OnProcess(double delta) => Logic.Input(new BattleOpeningLogic.Input.Process((float)delta));

    /// <summary>
    /// 光の帯が中央から左右へ伸びて文字が浮かび、最後に帯が閉じる
    /// </summary>
    private void ShowTitle(string text, float duration)
    {
        TitleLabel.Text = text;
        TitleLabel.Modulate = Colors.Transparent;
        TitleBack.PivotOffset = TitleBack.Size / 2f;
        TitleBack.Scale = new Vector2(0f, 1f);
        TitleBand.Show();

        float hold = duration - Fade * 2f;
        Tween tween = CreateTween();
        tween.TweenProperty(TitleBack, "scale:x", 1f, Fade).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(TitleLabel, "modulate", Colors.White, Fade);
        tween.TweenInterval(hold);
        tween.TweenProperty(TitleBack, "scale:x", 0f, Fade).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        tween.Parallel().TweenProperty(TitleLabel, "modulate", Colors.Transparent, Fade * 0.7f);
        tween.TweenCallback(Callable.From(TitleBand.Hide));
    }

    public void OnExitTree()
    {
        Binding.Dispose();
        ((System.IDisposable)Logic).Dispose();
    }
}
