namespace EternalJourney.Cores.Models.Ui;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 装備一覧の区分
/// </summary>
public enum EquipmentSection
{
    /// <summary>
    /// ステージと船
    /// </summary>
    Route,

    /// <summary>
    /// 武器
    /// </summary>
    Weapon,

    /// <summary>
    /// SPスキルとスキル
    /// </summary>
    Skill,

    /// <summary>
    /// 指揮官と作業クルー
    /// </summary>
    Crew,
}

/// <summary>
/// 装備一覧に並べる1つ分
/// </summary>
/// <param name="Section">区分</param>
/// <param name="Label">タイルの文字</param>
/// <param name="Info">選んだときに出す説明（アイコンもここに持つ）</param>
public readonly record struct EquipmentSlot(EquipmentSection Section, string Label, InfoEntry Info);

/// <summary>
/// 装備・クルー・ステージの説明を作る（選択画面とタイトルで共通）
/// </summary>
public static class EquipmentInfo
{
    /// <summary>
    /// スキル1つ分の説明（compact のときは本文を省く）
    /// </summary>
    /// <param name="type">スキル</param>
    /// <param name="caption">見出しの上の分類</param>
    /// <param name="compact">本文を省くか</param>
    /// <param name="fit">積んでいる武器との相性</param>
    public static InfoEntry Skill(SkillType type, string caption, bool compact, Fit fit = Fit.Neutral)
    {
        SkillDefinition skill = SkillCatalog.Get(type);
        return new InfoEntry(caption, skill.Name, EffectTones.NameOf(skill.Tone), compact ? "" : skill.FullDescription,
            FitStats(fit).Prepend(new InfoStat("CT", $"{skill.Cooldown:0}秒")).ToArray(), skill.IconPath, skill.Tone);
    }

    /// <summary>
    /// SPスキル1つ分の説明
    /// </summary>
    /// <param name="def">SPスキル</param>
    /// <param name="fit">積んでいる武器との相性</param>
    public static InfoEntry SpSkill(SpSkillDefinition def, Fit fit = Fit.Neutral)
    {
        var stats = new List<InfoStat>();
        if (def.Burst is { Damage: > 0f } burst)
        {
            stats.Add(new InfoStat("DMG", burst.Waves > 1 ? $"{burst.Damage:0} x{burst.Waves}" : $"{burst.Damage:0}"));
        }
        if (def.Barrage is SpBarrage barrage)
        {
            stats.Add(new InfoStat("爆発", $"{barrage.Damage:0} x{barrage.Count}"));
        }
        if (def.Heal > 0f)
        {
            stats.Add(new InfoStat("回復", $"{def.Heal:0}"));
        }
        if (def.DisplayDuration > 0f)
        {
            stats.Add(new InfoStat("TIME", $"{def.DisplayDuration:0}秒"));
        }
        stats.AddRange(FitStats(fit));
        return new InfoEntry("SP SKILL", def.Name, EffectTones.NameOf(def.Tone), def.Description, stats, def.IconPath, def.Tone);
    }

    /// <summary>
    /// 積んでいる武器との相性の欄（ふつうに効くものには出さない）
    /// </summary>
    private static InfoStat[] FitStats(Fit fit) => fit switch
    {
        Fit.Good => new[] { new InfoStat("今の武器", "よく合う") },
        Fit.Weak => new[] { new InfoStat("今の武器", "効かない") },
        _ => Array.Empty<InfoStat>(),
    };

    /// <summary>
    /// 武器1つ分の説明
    /// </summary>
    public static InfoEntry Weapon(WeaponDefinition def, string caption) =>
        new(caption, def.Name, def.Trait, string.Join("\n", new[] { def.Description, WeaponReactions.PartnerText(def.Type) }.Where(s => s.Length > 0)),
            Array.Empty<InfoStat>(), def.IconPath);

    /// <summary>
    /// 武器1つ分の説明（今の強化レベルでの性能つき）
    /// </summary>
    public static InfoEntry Weapon(WeaponDefinition def, string caption, int level)
    {
        WeaponSpec spec = def.Spec;
        float damage = spec.Damage * WeaponCatalog.MountMultiplier(def, level);
        return Weapon(def, caption) with
        {
            Stats = new[]
            {
                new InfoStat("LV", $"{level}"),
                new InfoStat("威力", spec.Pellets > 1 ? $"{damage:0.00} x{spec.Pellets}" : $"{damage:0.00}"),
                new InfoStat(spec.IsCharge ? "溜め" : "間隔", $"{spec.Interval:0.##}秒"),
            },
        };
    }

    /// <summary>
    /// クルー1人分の説明
    /// </summary>
    public static InfoEntry Crew(CrewDefinition crew) =>
        new(crew.Role == CrewRole.Commander ? "COMMANDER" : "WORKER",
            crew.Name,
            CrewCatalog.PersonalityName(crew.Personality),
            CrewCatalog.PassiveText(crew.Passive),
            Array.Empty<InfoStat>());

    /// <summary>
    /// クルー1人分の説明（今の訓練レベルでの効果つき）
    /// </summary>
    public static InfoEntry Crew(CrewDefinition crew, int level) => Crew(crew.Trained(level)) with
    {
        Stats = new[] { new InfoStat("LV", $"{level}") },
        IconPath = crew.IconPath,
    };

    /// <summary>
    /// ステージの説明（開いていなければ、開く条件）
    /// </summary>
    public static InfoEntry Stage(StageDefinition stage, bool open)
    {
        string caption = $"STAGE {(int)stage.Id + 1}";
        if (!open)
        {
            string previous = StageCatalog.Previous(stage.Id)?.Name ?? "";
            return new InfoEntry("LOCKED / 未到達", "？？？", "", $"「{previous}」のボスを倒すと、ここへ出撃できる。", Array.Empty<InfoStat>());
        }
        return new InfoEntry(
            caption,
            stage.Name,
            "",
            $"{stage.Description}\nよく出る敵: {stage.FeaturedText}",
            new[]
            {
                new InfoStat("ボス", stage.BossName),
                new InfoStat("敵の強さ", $"x{stage.HpMultiplier:0.0}"),
                new InfoStat("コア", $"x{stage.CoreMultiplier:0.0}"),
            });
    }

    /// <summary>
    /// 乗っている船の説明（船の恒久強化も足した性能つき）
    /// </summary>
    public static InfoEntry Ship(ShipDefinition ship, ResearchBonus bonus) =>
        new("SHIP", ship.Name, ship.Trait, ship.Description,
            new[]
            {
                new InfoStat("HP", $"{ShipCatalog.BASE_MAX_HP + bonus.ShipMaxHp:0}"),
                new InfoStat("装甲", $"{bonus.ShipDef:0}"),
                new InfoStat("攻撃", Signed(bonus.AtkRate)),
                new InfoStat("射撃間隔", Signed(bonus.FireIntervalMultiplier - 1f)),
            },
            ship.IconPath);

    /// <summary>
    /// 出撃の構成を、装備一覧の並び順に並べる
    /// </summary>
    public static IReadOnlyList<EquipmentSlot> Slots(Loadout loadout, ProgressData progress)
    {
        StageDefinition stage = StageCatalog.Get(loadout.Stage);
        ShipDefinition ship = ShipCatalog.Get(progress.Ship);
        SpSkillDefinition sp = SpSkillCatalog.Get(loadout.SpSkill);
        var slots = new List<EquipmentSlot>
        {
            new(EquipmentSection.Route, stage.Name, Stage(stage, open: true) with { IconPath = stage.ImagePath }),
            new(EquipmentSection.Route, ship.Name, Ship(ship, progress.StartingBonus())),
        };
        slots.AddRange(loadout.Weapons.Select((type, slot) =>
        {
            WeaponDefinition def = WeaponCatalog.Get(type);
            int level = progress.LevelOf(ProgressCatalog.IdOf(type));
            return new EquipmentSlot(EquipmentSection.Weapon, $"{def.Name}\nLV {level}",
                Weapon(def, $"WEAPON / {WeaponCatalog.SlotName(slot)}", level));
        }));
        slots.Add(new(EquipmentSection.Skill, sp.Name, SpSkill(sp, LoadoutFit.Of(sp, loadout.Weapons))));
        slots.AddRange(loadout.Skills.Select(skill =>
            new EquipmentSlot(EquipmentSection.Skill, SkillCatalog.Get(skill).Name, Skill(skill, "SKILL", compact: false, LoadoutFit.Of(SkillCatalog.Get(skill), loadout.Weapons)))));
        slots.AddRange(CrewCatalog.Commanders.Where(crew => crew.Id == loadout.CommanderId)
            .Concat(loadout.WorkerIds.SelectMany(id => CrewCatalog.Workers.Where(crew => crew.Id == id)))
            .Select(crew =>
            {
                int level = progress.LevelOf(ProgressCatalog.IdOfCrew(crew.Id));
                return new EquipmentSlot(EquipmentSection.Crew, $"{crew.Name}\nLV {level}", Crew(crew, level));
            }));
        return slots;
    }

    private static string Signed(float rate) => $"{MathF.Round(rate * 100f):+0;-0;0}%";
}
