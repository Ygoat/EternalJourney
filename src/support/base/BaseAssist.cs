namespace EternalJourney.Support.Base;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Game.Domain;
using EternalJourney.Support.Base.State;
using Godot;

/// <summary>
/// 援護インターフェース
/// </summary>
public interface IBaseAssist : INode2D
{
}

/// <summary>
/// 船のまわりに出る援護の基底クラス（始まりと終わり、攻撃の時機は AssistLogic が決め、派生クラスは出し方だけを持つ）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BaseAssist : Node2D, IBaseAssist
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IAssistLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    [Dependency]
    public IGameRepo GameRepo => this.DependOn<IGameRepo>();
    #endregion Dependencies

    /// <summary>
    /// 援護の働き
    /// </summary>
    protected virtual AssistSpec Spec => throw new NotImplementedException();

    public void Setup()
    {
        Logic = new AssistLogic();
        Binding = Logic.Bind();
        Visible = false;
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Logic.Set(GameRepo);
        Logic.Set(Spec);
        Binding
            .OnOutput((in AssistLogic.Output.Prepared _) => OnPrepared())
            .OnOutput((in AssistLogic.Output.Begun output) =>
            {
                Visible = true;
                OnBegun(output.Duration);
            })
            .OnOutput((in AssistLogic.Output.Attacked _) => OnAttacked())
            .OnOutput((in AssistLogic.Output.Advanced output) => OnAdvanced(output))
            .OnOutput((in AssistLogic.Output.Ended _) => OnEnded())
            .OnOutput((in AssistLogic.Output.ProcessingChanged output) => SetPhysicsProcess(output.Enabled));
        Logic.Start<AssistState.Idle>();
    }

    public void OnPhysicsProcess(double delta) => Logic.Input(new AssistLogic.Input.Process((float)delta));

    /// <summary>
    /// バトルの始まりに、この援護を装備していれば呼ばれる
    /// </summary>
    protected virtual void OnPrepared()
    {
    }

    protected virtual void OnBegun(float duration)
    {
    }

    protected virtual void OnAttacked()
    {
    }

    protected virtual void OnAdvanced(AssistLogic.Output.Advanced time)
    {
    }

    protected virtual void OnEnded() => Visible = false;

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
