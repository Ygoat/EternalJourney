namespace EternalJourney.Cores.Models.Save;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 出撃の構成（ステージ・スキル・SPスキル・武器・クルー）。クルーは ID で持つ
/// </summary>
public sealed record Loadout
{
    /// <summary>
    /// ステージ（ステージがなかった頃のセーブでは最初のステージになる）
    /// </summary>
    public StageId Stage { get; init; }

    /// <summary>
    /// スキル
    /// </summary>
    public IReadOnlyList<SkillType> Skills { get; init; } = Array.Empty<SkillType>();

    /// <summary>
    /// SPスキル
    /// </summary>
    public SpSkillType SpSkill { get; init; }

    /// <summary>
    /// 武器（銃座 0〜3 の順）
    /// </summary>
    public IReadOnlyList<WeaponType> Weapons { get; init; } = Array.Empty<WeaponType>();

    /// <summary>
    /// 指揮官の ID
    /// </summary>
    public int CommanderId { get; init; }

    /// <summary>
    /// 作業クルーの ID
    /// </summary>
    public IReadOnlyList<int> WorkerIds { get; init; } = Array.Empty<int>();

    /// <summary>
    /// そのまま出撃できる構成か（手で書き換えられた・古い版のセーブで、今はない武器やクルーを指していないか）
    /// </summary>
    public bool IsValid() =>
        Skills is not null && Weapons is not null && WorkerIds is not null
        && Skills.All(type => type != SkillType.None && Enum.IsDefined(type))
        && Enum.IsDefined(Stage)
        && Enum.IsDefined(SpSkill)
        && Weapons.Count == WeaponCatalog.SLOT_COUNT && Weapons.All(Enum.IsDefined)
        && CrewCatalog.Commanders.Any(c => c.Id == CommanderId)
        && WorkerIds.Count == CrewCatalog.WORKER_COUNT
        && WorkerIds.Distinct().Count() == WorkerIds.Count
        && WorkerIds.All(id => CrewCatalog.Workers.Any(c => c.Id == id));

    /// <summary>
    /// 中身が同じ構成か（一覧の中身まで比べる）
    /// </summary>
    public bool SameAs(Loadout other) =>
        Stage == other.Stage
        && SpSkill == other.SpSkill
        && CommanderId == other.CommanderId
        && Skills.SequenceEqual(other.Skills)
        && Weapons.SequenceEqual(other.Weapons)
        && WorkerIds.SequenceEqual(other.WorkerIds);
}
