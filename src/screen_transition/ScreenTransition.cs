namespace EternalJourney.ScreenTransition;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Display;
using EternalJourney.ScreenTransition.State;
using Godot;

/// <summary>
/// 画面の切り替えインターフェース
/// </summary>
public interface IScreenTransition : IControl
{
}

/// <summary>
/// 画面を切り替えるときに、いちばん手前に重ねる幕（暗転と、格納庫の扉）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class ScreenTransition : Control, IScreenTransition
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IScreenTransitionLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// 暗転の幕
    /// </summary>
    [Node]
    public ColorRect Black { get; set; } = default!;

    /// <summary>
    /// 上から降りる扉
    /// </summary>
    [Node]
    public Control UpperDoor { get; set; } = default!;

    /// <summary>
    /// 下から上がる扉
    /// </summary>
    [Node]
    public Control LowerDoor { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());
    #endregion Dependencies

    public void Setup()
    {
        Logic = new ScreenTransitionLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(AppRepo);
        Binding
            .OnOutput((in ScreenTransitionLogic.Output.ActiveChanged output) =>
            {
                Visible = output.Active;
                SetProcess(output.Active);
            })
            .OnOutput((in ScreenTransitionLogic.Output.ShieldChanged output) =>
                MouseFilter = output.Enabled ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore)
            .OnOutput((in ScreenTransitionLogic.Output.CoverChanged output) => Draw(output.Cover, output.Amount));
        Logic.Start<ScreenTransitionState.Open>();
    }

    public void OnProcess(double delta) => Logic.Input(new ScreenTransitionLogic.Input.Tick((float)delta));

    /// <summary>
    /// 隠れている割合に合わせて幕を動かす
    /// </summary>
    private void Draw(ScreenCover cover, float amount)
    {
        bool door = cover == ScreenCover.Door;
        Black.Visible = !door;
        UpperDoor.Visible = door;
        LowerDoor.Visible = door;
        // 動き始めと終わりを滑らかにする
        float eased = Mathf.SmoothStep(0f, 1f, amount);
        Black.Modulate = new Color(1f, 1f, 1f, eased);
        UpperDoor.Position = new Vector2(0f, -UpperDoor.Size.Y * (1f - eased));
        LowerDoor.Position = new Vector2(0f, Size.Y - LowerDoor.Size.Y * eased);
    }

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
