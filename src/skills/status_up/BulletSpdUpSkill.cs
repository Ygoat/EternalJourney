namespace EternalJourney.Skills;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Skill;

public interface IBulletSpdUpSkill : ISkillNode { }

[Meta(typeof(IAutoNode))]
public partial class BulletSpdUpSkill : StatusUpSkillBase, IBulletSpdUpSkill
{
    protected override SkillType SkillKind => SkillType.BulletSpdUp;

    /// <summary>
    /// 1スタックごとの弾速の上昇（速すぎると弾が見えなくなるため控えめにする）
    /// </summary>
    public const float SPD_PER_STACK = 0.08f;

    protected override void ApplyEffect(int stackCount) => BattleRepo.BulletSpdMultiplier = 1.0f + stackCount * SPD_PER_STACK;
    protected override void ResetEffect() => BattleRepo.BulletSpdMultiplier = 1.0f;
}
