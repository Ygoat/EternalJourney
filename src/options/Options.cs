namespace EternalJourney.Options;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Options.State;
using Godot;

/// <summary>
/// オプション画面のインターフェース
/// </summary>
public interface IOptions : IControl
{
}

/// <summary>
/// タイトルに重ねて出すオプション画面
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Options : Control, IOptions
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IOptionsLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    [Node]
    public IButton CloseButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());
    #endregion Dependencies

    public void Setup()
    {
        Logic = new OptionsLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(AppRepo);
        Binding.OnOutput((in OptionsLogic.Output.VisibilityChanged output) => Visible = output.Visible);
        CloseButton.Pressed += OnClosePressed;
        Logic.Start<OptionsState.Closed>();
    }

    private void OnClosePressed() => Logic.Input(new OptionsLogic.Input.ClosePressed());

    public void OnExitTree()
    {
        CloseButton.Pressed -= OnClosePressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
