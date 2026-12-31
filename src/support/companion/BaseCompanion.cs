namespace EternalJourney.Support.Companion;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Support.Companion.State;
using Godot;

/// <summary>
/// 付き従う味方インターフェース
/// </summary>
public interface IBaseCompanion : INode2D
{
}

/// <summary>
/// 研究で付く味方の基底クラス（現れる・攻撃する時機は CompanionLogic が決め、派生クラスは出し方だけを持つ）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BaseCompanion : Node2D, IBaseCompanion
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ICompanionLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    /// <summary>
    /// 威力と間隔
    /// </summary>
    protected virtual CompanionLogic.Settings Settings => throw new NotImplementedException();

    public void Setup()
    {
        Logic = new CompanionLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Logic.Set(Settings);
        Binding
            .OnOutput((in CompanionLogic.Output.PresenceChanged output) =>
            {
                Visible = output.Present;
                SetPhysicsProcess(output.Present);
            })
            .OnOutput((in CompanionLogic.Output.CountChanged output) => OnCountChanged(output.Count))
            .OnOutput((in CompanionLogic.Output.Attacked output) => OnAttacked(output.Atk));
        Logic.Start<CompanionState.Absent>();
    }

    public void OnPhysicsProcess(double delta)
    {
        OnMoved((float)delta);
        Logic.Input(new CompanionLogic.Input.Process((float)delta));
    }

    protected virtual void OnCountChanged(int count)
    {
    }

    protected virtual void OnMoved(float delta)
    {
    }

    protected virtual void OnAttacked(float atk)
    {
    }

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
