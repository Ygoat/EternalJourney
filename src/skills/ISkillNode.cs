namespace EternalJourney.Skills;

using Chickensoft.GodotNodeInterfaces;

/// <summary>
/// スキルインターフェース
/// </summary>
public interface ISkillNode : INode
{
    /// <summary>
    /// 発動する
    /// </summary>
    void Activate();
}
