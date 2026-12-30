namespace EternalJourney.BattleEnding;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleEnding.State;
using Godot;

/// <summary>
/// バトルの終わりの演出インターフェース
/// </summary>
public interface IBattleEnding : IControl
{
}

/// <summary>
/// バトルの終わりの演出（撃墜された船が沈む間に、画面を暗くする。進行は BattleEndingLogic が決める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BattleEnding : Control, IBattleEnding
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IBattleEndingLogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// 画面を覆う黒
    /// </summary>
    [Node]
    public IColorRect Darkness { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    public void Setup()
    {
        Logic = new BattleEndingLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Binding.OnOutput((in BattleEndingLogic.Output.DarknessChanged output) =>
            Darkness.Color = new Color(0f, 0f, 0f, output.Darkness));
        Logic.Start<BattleEndingState.Watching>();
        SetProcess(true);
    }

    public void OnProcess(double delta) => Logic.Input(new BattleEndingLogic.Input.Process((float)delta));

    public void OnExitTree()
    {
        Binding.Dispose();
        ((System.IDisposable)Logic).Dispose();
    }
}
