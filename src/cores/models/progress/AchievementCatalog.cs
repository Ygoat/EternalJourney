namespace EternalJourney.Cores.Models.Progress;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 実績の1項目
/// </summary>
/// <param name="Id">セーブに残す名前（変えないこと）</param>
/// <param name="Name">表示名</param>
/// <param name="Description">条件の説明</param>
/// <param name="Cores">達成でもらえるコア</param>
/// <param name="Goal">目標の数</param>
/// <param name="Current">今の数（目標以上で達成）</param>
/// <param name="IsTime">数が秒数か（表示を分と秒にする）</param>
public sealed record AchievementDefinition(
    string Id, string Name, string Description, int Cores, long Goal, Func<PlayRecords, ProgressData, long> Current,
    bool IsTime = false)
{
    public bool IsDone(PlayRecords records, ProgressData data) => Current(records, data) >= Goal;
}

/// <summary>
/// 実績の進み
/// </summary>
/// <param name="Current">今の数（目標で頭打ち）</param>
/// <param name="Done">達成した</param>
/// <param name="Claimed">報酬を受け取った</param>
public readonly record struct AchievementState(long Current, bool Done, bool Claimed);

/// <summary>
/// 実績のマスタ。累計の記録と進み具合だけから判定するので、古いセーブでも遡って達成になる
/// </summary>
public static class AchievementCatalog
{
    private static readonly string[] _weaponIds = WeaponCatalog.All.Select(weapon => ProgressCatalog.IdOf(weapon.Type)).ToArray();

    private static readonly string[] _shipIds = ShipCatalog.All.Select(ship => ProgressCatalog.IdOf(ship.Type)).ToArray();

    private static readonly string[] _enemyIds = CodexCatalog.Of(CodexKind.Enemy).Select(entry => entry.Id).ToArray();

    private static readonly string[] _evolutionIds = EvolutionCatalog.All.Select(evolution => CodexCatalog.IdOf(evolution.Type)).ToArray();

    private static readonly string[] _reactionIds = StatusReactions.All.Select(def => CodexCatalog.IdOf(def.Reaction)).ToArray();

    /// <summary>
    /// すべての実績（表示順）
    /// </summary>
    public static readonly IReadOnlyList<AchievementDefinition> All = new AchievementDefinition[]
    {
        new("Kills100", "初陣の戦果", "敵を累計100体倒す", 20, 100, (records, _) => records.TotalKills),
        new("Kills1000", "掃討者", "敵を累計1,000体倒す", 60, 1_000, (records, _) => records.TotalKills),
        new("Kills10000", "殲滅者", "敵を累計10,000体倒す", 200, 10_000, (records, _) => records.TotalKills),
        new("Kills50000", "銀河の守り手", "敵を累計50,000体倒す", 500, 50_000, (records, _) => records.TotalKills),
        new("Boss1", "大物食い", "ボスを1体倒す", 30, 1, (records, _) => records.TotalBosses),
        new("Boss10", "ボスハンター", "ボスを累計10体倒す", 100, 10, (records, _) => records.TotalBosses),
        new("Boss50", "艦隊の天敵", "ボスを累計50体倒す", 300, 50, (records, _) => records.TotalBosses),
        new("ClearNebula", "星雲を抜けて", "星雲のボスを倒す", 80, 1, (_, data) => Cleared(data, StageId.Nebula)),
        new("ClearGraveyard", "墓場の夜明け", "廃船の墓場のボスを倒す", 150, 1, (_, data) => Cleared(data, StageId.Graveyard)),
        new("ClearFortress", "旅の果て", "敵要塞のボスを倒す", 300, 1, (_, data) => Cleared(data, StageId.Fortress)),
        new("Survive5", "粘り強い船", "1回の出撃で5分生き残る", 40, 300, (records, _) => (long)records.BestTimeSeconds, true),
        new("Survive10", "不沈艦", "1回の出撃で10分生き残る", 120, 600, (records, _) => (long)records.BestTimeSeconds, true),
        new("Threat20", "極限の戦場", "脅威 LV 20 に届く", 250, 20, (records, _) => records.BestThreatLevel),
        new("Battles10", "旅慣れた一行", "10回出撃する", 30, 10, (records, _) => records.TotalBattles),
        new("Battles100", "百戦の旅", "100回出撃する", 150, 100, (records, _) => records.TotalBattles),
        new("AllWeapons", "武器庫の主", "武器をすべて解放する", 150, _weaponIds.Length, (_, data) => Owned(data, _weaponIds)),
        new("AllShips", "船団長", "船をすべて手に入れる", 200, _shipIds.Length, (_, data) => Owned(data, _shipIds)),
        new("Upgrades50", "たゆまぬ整備", "強化のレベルを合計50にする", 150, 50, (_, data) => data.Levels.Values.Sum(level => (long)level)),
        new("Evolution1", "進化の兆し", "武器を1種類進化させる", 40, 1, (_, data) => Recorded(data, _evolutionIds)),
        new("EvolutionAll", "進化の極み", "武器を4種類すべて進化させる", 150, _evolutionIds.Length, (_, data) => Recorded(data, _evolutionIds)),
        new("SynergyAll", "息の合った砲撃", "状態異常の掛け合わせを10種類すべて起こす", 100, _reactionIds.Length, (_, data) => Recorded(data, _reactionIds)),
        new("AllEnemies", "敵を知る者", "雑魚の図鑑を埋める", 100, _enemyIds.Length, (_, data) => Recorded(data, _enemyIds)),
    };

    private static readonly Dictionary<string, AchievementDefinition> _byId = All.ToDictionary(item => item.Id);

    /// <summary>
    /// 名前から探す（知らない名前なら null）
    /// </summary>
    public static AchievementDefinition? Find(string id) => _byId.GetValueOrDefault(id);

    private static long Cleared(ProgressData data, StageId stage) => data.ClearedStages.Contains(stage) ? 1 : 0;

    private static long Owned(ProgressData data, string[] ids) => ids.Count(data.IsUnlocked);

    private static long Recorded(ProgressData data, string[] ids) => ids.Count(data.Codex.ContainsKey);
}
