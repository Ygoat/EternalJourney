namespace EternalJourney.Cores.Models.Progress;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Stages;

/// <summary>
/// 試合をまたいで積み上がる進み具合（コア・解放・強化）
/// </summary>
public sealed record ProgressData
{
    /// <summary>
    /// 持っているコア
    /// </summary>
    public long Cores { get; init; }

    /// <summary>
    /// 解放したものの名前（最初から使えるものは入れない）
    /// </summary>
    public IReadOnlyList<string> Unlocked { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 強化のレベル（上げていないものは入れない）
    /// </summary>
    public IReadOnlyDictionary<string, int> Levels { get; init; } = new Dictionary<string, int>();

    /// <summary>
    /// 乗っている船
    /// </summary>
    public ShipType Ship { get; init; }

    /// <summary>
    /// ボスを倒したステージ
    /// </summary>
    public IReadOnlyList<StageId> ClearedStages { get; init; } = Array.Empty<StageId>();

    /// <summary>
    /// 普段の稼ぎ（1分あたりのコア。最近の試合ほど重く見る）
    /// </summary>
    public float EarnRate { get; init; }

    /// <summary>
    /// 最後に遊んでいた時刻（留守中の報酬に使う）
    /// </summary>
    public DateTimeOffset? LastSeen { get; init; }

    /// <summary>
    /// 図鑑に載ったものと、その回数（撃破数・取得数。会っただけなら 0。武器は解放の状態から分かるので入れない）
    /// </summary>
    public IReadOnlyDictionary<string, int> Codex { get; init; } = new Dictionary<string, int>();

    /// <summary>
    /// 報酬を受け取った実績
    /// </summary>
    public IReadOnlyList<string> Claimed { get; init; } = Array.Empty<string>();

    /// <summary>
    /// 図鑑に載っているか（武器は解放していれば載る）
    /// </summary>
    public bool IsKnown(CodexEntry entry) =>
        entry.Kind == CodexKind.Weapon ? IsUnlocked(entry.Id) : Codex.ContainsKey(entry.Id);

    /// <summary>
    /// 試合の記録を図鑑に足した後の進み具合
    /// </summary>
    public ProgressData Discover(IReadOnlyDictionary<string, int> findings)
    {
        var codex = new Dictionary<string, int>(Codex);
        foreach ((string id, int count) in findings.Where(pair => CodexCatalog.IsRecordable(pair.Key)))
        {
            codex[id] = codex.GetValueOrDefault(id) + count;
        }
        return this with { Codex = codex };
    }

    /// <summary>
    /// 持っているか（最初から使えるものも含む）
    /// </summary>
    public bool IsUnlocked(string id) => ProgressCatalog.Find(id)?.UnlockPrice == 0 || Unlocked.Contains(id);

    /// <summary>
    /// 出撃できるステージか（最初のステージと、1つ前のボスを倒したステージ）
    /// </summary>
    public bool IsOpen(StageId stage) =>
        StageCatalog.Previous(stage) is not StageDefinition previous || ClearedStages.Contains(previous.Id);

    /// <summary>
    /// ステージのボスを倒した後の進み具合（図鑑ができる前に倒したステージは、最初からいたボスを図鑑に載せる）
    /// </summary>
    public ProgressData Clear(StageId stage)
    {
        ProgressData cleared = ClearedStages.Contains(stage)
            ? this
            : this with { ClearedStages = ClearedStages.Append(stage).ToArray() };
        string[] bosses = StageCatalog.Get(stage).Bosses.Select(CodexCatalog.IdOf).ToArray();
        string boss = bosses[0];
        return bosses.Any(Codex.ContainsKey) ? cleared : cleared with { Codex = new Dictionary<string, int>(Codex) { [boss] = 1 } };
    }

    public int LevelOf(string id) => Levels.GetValueOrDefault(id);

    /// <summary>
    /// 次に払う値段（未解放なら解放、解放済みなら次の強化。もう買うものがなければ null）
    /// </summary>
    public int? PriceOf(string id)
    {
        if (ProgressCatalog.Find(id) is not ProgressItem item)
        {
            return null;
        }
        if (!IsUnlocked(id))
        {
            return item.UnlockPrice;
        }
        int level = LevelOf(id);
        return item.Upgrade is UpgradeTrack track && level < track.MaxLevel ? track.PriceAt(level) : null;
    }

    public bool CanBuy(string id) => PriceOf(id) is int price && Cores >= price;

    /// <summary>
    /// 1つ買った後の進み具合（買えなければそのまま返す）
    /// </summary>
    public ProgressData Buy(string id)
    {
        if (!CanBuy(id))
        {
            return this;
        }
        ProgressData paid = this with { Cores = Cores - PriceOf(id)!.Value };
        return IsUnlocked(id)
            ? paid with { Levels = new Dictionary<string, int>(Levels) { [id] = LevelOf(id) + 1 } }
            : paid with { Unlocked = Unlocked.Append(id).ToArray() };
    }

    /// <summary>
    /// 試合の始めから掛かっている強化（船の種類と、船の恒久強化）
    /// </summary>
    public ResearchBonus StartingBonus() =>
        Enum.GetValues<ShipUpgrade>().Aggregate(
            ShipCatalog.Get(Ship).Bonus,
            (bonus, type) => ProgressCatalog.AddUpgrade(bonus, type, LevelOf(ProgressCatalog.IdOf(type))));

    /// <summary>
    /// 欠けた項目を補い、範囲外の値を直す（手で書き換えられたセーブでも動くように）
    /// </summary>
    public ProgressData Sanitize()
    {
        var clean = this with
        {
            Cores = Math.Max(0L, Cores),
            Unlocked = (Unlocked ?? Array.Empty<string>()).Where(id => id is not null).Distinct().ToArray(),
            Levels = (Levels ?? new Dictionary<string, int>())
                .Where(pair => ProgressCatalog.Find(pair.Key)?.Upgrade is not null && pair.Value > 0)
                .ToDictionary(pair => pair.Key, pair => Math.Min(pair.Value, ProgressCatalog.Find(pair.Key)!.Upgrade!.MaxLevel)),
            ClearedStages = (ClearedStages ?? Array.Empty<StageId>()).Where(Enum.IsDefined).Distinct().ToArray(),
            EarnRate = float.IsFinite(EarnRate) ? Math.Max(0f, EarnRate) : 0f,
            Codex = (Codex ?? new Dictionary<string, int>())
                .Where(pair => CodexCatalog.IsRecordable(pair.Key))
                .ToDictionary(pair => pair.Key, pair => Math.Max(0, pair.Value)),
            Claimed = (Claimed ?? Array.Empty<string>())
                .Where(id => id is not null && AchievementCatalog.Find(id) is not null).Distinct().ToArray(),
        };
        clean = clean.ClearedStages.Aggregate(clean, (data, stage) => data.Clear(stage));
        return Enum.IsDefined(clean.Ship) && clean.IsUnlocked(ProgressCatalog.IdOf(clean.Ship))
            ? clean
            : clean with { Ship = ShipType.Standard };
    }

    /// <summary>
    /// コアがなかった頃のセーブから作る。これまでの戦果のぶんのコアを渡し、前回の構成に入っているものは解放済みにする
    /// </summary>
    public static ProgressData FromOldSave(PlayRecords records, Loadout? loadout)
    {
        int cores = CoreReward.ForTotals(records);
        double minutes = records.TotalTimeSeconds / 60.0;
        IEnumerable<string> used = loadout is null
            ? Array.Empty<string>()
            : loadout.Weapons.Select(ProgressCatalog.IdOf)
                .Append(ProgressCatalog.IdOf(loadout.SpSkill))
                .Concat(loadout.WorkerIds.Append(loadout.CommanderId).Select(ProgressCatalog.IdOfCrew));
        return new ProgressData
        {
            Cores = cores,
            Unlocked = used.Distinct().Where(id => ProgressCatalog.Find(id) is { UnlockPrice: > 0 }).ToArray(),
            EarnRate = minutes > 1.0 ? (float)(cores / minutes) : 0f,
        };
    }
}
