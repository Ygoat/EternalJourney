namespace EternalJourney.Cores.Models.Save;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Stages;

/// <summary>
/// 戦歴に残す1回分のバトル
/// </summary>
public sealed record BattleRecord
{
    /// <summary>
    /// 終わった日時
    /// </summary>
    public DateTimeOffset EndedAt { get; init; }

    /// <summary>
    /// 戦ったステージ
    /// </summary>
    public StageId Stage { get; init; }

    public int Score { get; init; }

    public float TimeSeconds { get; init; }

    public int Kills { get; init; }

    public int Bosses { get; init; }

    public int ThreatLevel { get; init; }

    /// <summary>
    /// 船を撃墜されて終わった（途中で切り上げた時は false）
    /// </summary>
    public bool Sunk { get; init; }

    /// <summary>
    /// 出撃の構成（今は使えないものを含む時は null）
    /// </summary>
    public Loadout? Loadout { get; init; }

    /// <summary>
    /// 与えたダメージの内訳
    /// </summary>
    public DamageReport? Damage { get; init; }

    /// <summary>
    /// 1分間に与えた最大のダメージ（古い記録では 0）
    /// </summary>
    public float MaxDamage { get; init; }

    /// <summary>
    /// 最大の DPS（古い記録では 0）
    /// </summary>
    public float MaxDps { get; init; }

    /// <summary>
    /// バトルの結果から作る
    /// </summary>
    public static BattleRecord Of(BattleResult result, Loadout? loadout, DateTimeOffset endedAt) => new()
    {
        EndedAt = endedAt,
        Stage = result.Stage,
        Score = result.Score,
        TimeSeconds = result.TimeSeconds,
        Kills = result.Kills,
        Bosses = result.Bosses,
        ThreatLevel = result.ThreatLevel,
        Sunk = result.Sunk,
        Loadout = loadout,
        Damage = result.Damage,
        MaxDamage = result.MaxDamage,
        MaxDps = result.MaxDps,
    };
}

/// <summary>
/// 戦歴（新しい順）
/// </summary>
public static class BattleHistory
{
    /// <summary>
    /// 残しておく数
    /// </summary>
    public const int MAX = 10;

    public static IReadOnlyList<BattleRecord> Empty { get; } = Array.Empty<BattleRecord>();

    /// <summary>
    /// 先頭に足し、あふれた古いものを捨てる
    /// </summary>
    public static IReadOnlyList<BattleRecord> With(this IReadOnlyList<BattleRecord> history, BattleRecord record) =>
        history.Prepend(record).Take(MAX).ToArray();

    /// <summary>
    /// 読めない記録を捨て、使えない構成や内訳を空にする
    /// </summary>
    public static IReadOnlyList<BattleRecord> Sanitize(IReadOnlyList<BattleRecord?>? history) =>
        (history ?? Empty)
            .OfType<BattleRecord>()
            .Where(record => Enum.IsDefined(record.Stage))
            .Take(MAX)
            .Select(record => record with
            {
                Loadout = record.Loadout?.IsValid() == true ? record.Loadout : null,
                Damage = record.Damage?.Shares?.All(share => share?.Name is not null) == true ? record.Damage : null,
            })
            .ToArray();
}
