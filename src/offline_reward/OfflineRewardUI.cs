namespace EternalJourney.OfflineReward;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.OfflineReward.State;
using Godot;

/// <summary>
/// 留守中の報酬の受け取り画面インターフェース
/// </summary>
public interface IOfflineRewardUI : IControl
{
}

/// <summary>
/// 留守中の報酬の受け取り画面（タイトルの上に重ねて出す）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class OfflineRewardUI : Control, IOfflineRewardUI
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IOfflineRewardLogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 現れるまでの時間（秒）
    /// </summary>
    [Export]
    public float FadeDuration { get; set; } = 0.4f;
    #endregion Exports

    #region Nodes
    [Node]
    public ILabel AwayLabel { get; set; } = default!;

    [Node]
    public ILabel CoresLabel { get; set; } = default!;

    [Node]
    public IButton ClaimButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    public void Setup()
    {
        Logic = new OfflineRewardLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(AppRepo);
        Logic.Set(ProgressRepo);
        Binding
            .OnOutput((in OfflineRewardLogic.Output.Offered output) =>
            {
                AwayLabel.Text = output.AwayText;
                CoresLabel.Text = output.CoresText;
                Modulate = new Color(1f, 1f, 1f, 0f);
                Show();
                CreateTween().TweenProperty(this, "modulate:a", 1f, FadeDuration);
            })
            .OnOutput((in OfflineRewardLogic.Output.Closed _) => Hide());
        ClaimButton.Pressed += OnClaimPressed;
        Logic.Start<OfflineRewardState.Hidden>();
    }

    private void OnClaimPressed() => Logic.Input(new OfflineRewardLogic.Input.ClaimPressed());

    public void OnExitTree()
    {
        ClaimButton.Pressed -= OnClaimPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
