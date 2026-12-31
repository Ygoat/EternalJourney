namespace EternalJourney.Skills;

using System;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Skills.State;
using Godot;

/// <summary>
/// スキル1つ分のノード。効果の内容は SkillCatalog、続けての発動と時間切れは SkillLogic が決める
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SkillNode : Node, ISkillNode
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ISkillLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    /// <summary>
    /// 担当するスキル（ツリーに入れる前に設定する）
    /// </summary>
    public SkillDefinition Definition { get; set; } = SkillCatalog.All[0];

    public void Setup()
    {
        Logic = new SkillLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Logic.Set(Definition);
        Binding.OnOutput((in SkillLogic.Output.ProcessingChanged output) => SetProcess(output.Enabled));
        Logic.Start<SkillState.Inactive>();
    }

    public void OnProcess(double delta) => Logic.Input(new SkillLogic.Input.Process((float)delta));

    public void Activate() => Logic.Input(new SkillLogic.Input.Activate());

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
