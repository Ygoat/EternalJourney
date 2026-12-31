namespace EternalJourney.Cores.Models.Ui;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// ビルドの一覧に並べる1つ分の表示
/// </summary>
/// <param name="Name">枠の名前</param>
/// <param name="Detail">行き先のステージ（空の枠では、空だと分かる文字）</param>
/// <param name="IconPaths">武器の絵（空の枠では空）</param>
/// <param name="Empty">何も入っていないか</param>
public readonly record struct BuildSlotView(string Name, string Detail, IReadOnlyList<string> IconPaths, bool Empty);

/// <summary>
/// 保存したビルドの説明を作る（格納庫・出撃前・結果画面で共通）
/// </summary>
public static class BuildInfo
{
    /// <summary>
    /// 最後に出撃した構成の名前
    /// </summary>
    public const string LAST_NAME = "前回のビルド";

    private const string EMPTY = "空き";

    /// <summary>
    /// 枠の名前
    /// </summary>
    public static string NameOf(int slot) => $"ビルド {slot + 1}";

    /// <summary>
    /// すべての枠の表示
    /// </summary>
    public static IReadOnlyList<BuildSlotView> Views(IReadOnlyList<Loadout?> builds) =>
        builds.Select((build, slot) => View(NameOf(slot), build)).ToArray();

    /// <summary>
    /// 枠1つ分の表示
    /// </summary>
    public static BuildSlotView View(string name, Loadout? build) => build is null
        ? new BuildSlotView(name, EMPTY, Array.Empty<string>(), true)
        : new BuildSlotView(name, StageCatalog.Get(build.Stage).Name,
            build.Weapons.Select(type => WeaponCatalog.Get(type).IconPath).ToArray(), false);

    /// <summary>
    /// 武器・SP・指揮官・スキルの一覧
    /// </summary>
    public static string BodyOf(Loadout build) => string.Join("\n",
        $"武器: {string.Join(" / ", build.Weapons.Select(type => WeaponCatalog.Get(type).Name))}",
        $"SP: {SpSkillCatalog.Get(build.SpSkill).Name}   指揮官: {CrewCatalog.Commanders.First(crew => crew.Id == build.CommanderId).Name}",
        $"スキル: {string.Join(" / ", build.Skills.Select(type => SkillCatalog.Get(type).Name))}");

    /// <summary>
    /// ビルドの中身の説明
    /// </summary>
    public static InfoEntry Describe(string name, Loadout build)
    {
        string[] reactions = WeaponReactions.Formed(build.Weapons).Select(def => def.Name)
            .Concat(WeaponReactions.Infects(build.Weapons) ? new[] { WeaponReactions.INFECTION } : Array.Empty<string>()).ToArray();
        return new InfoEntry("BUILD", name, StageCatalog.Get(build.Stage).Name, BodyOf(build),
            reactions.Length == 0
                ? Array.Empty<InfoStat>()
                : new[] { new InfoStat("掛け合わせ", string.Join(" / ", reactions)) });
    }
}
