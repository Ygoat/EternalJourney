namespace EternalJourney.Cores.Models.Progress;

using System;
using System.Collections.Generic;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;

/// <summary>
/// 留守中の報酬
/// </summary>
/// <param name="Away">報酬の対象になった時間（上限で切った後）</param>
/// <param name="Cores">もらえるコア</param>
public readonly record struct OfflineReward(TimeSpan Away, int Cores);

/// <summary>
/// 1試合の報酬
/// </summary>
/// <param name="Cores">持ち帰ったコア</param>
/// <param name="OpenedStage">新しく出撃できるようになったステージ（なければ null）</param>
/// <param name="Achieved">この試合で達成した実績（なければ null か空）</param>
public readonly record struct BattleReward(
    int Cores, StageDefinition? OpenedStage, IReadOnlyList<AchievementDefinition>? Achieved = null);

/// <summary>
/// 持ち帰るコアの計算
/// </summary>
public static class CoreReward
{
    /// <summary>
    /// 1コアになる撃破数
    /// </summary>
    public const int KILLS_PER_CORE = 6;

    /// <summary>
    /// ボス1体のコア
    /// </summary>
    public const int BOSS_CORES = 25;

    /// <summary>
    /// 到達した脅威レベル1つぶんのコア
    /// </summary>
    public const int THREAT_CORES = 3;

    /// <summary>
    /// 留守中に稼ぐ割合（普段の稼ぎに対して）
    /// </summary>
    public const float OFFLINE_RATE = 0.25f;

    /// <summary>
    /// 留守中の報酬の上限
    /// </summary>
    public static readonly TimeSpan OfflineLimit = TimeSpan.FromHours(8);

    /// <summary>
    /// これより短い留守には報酬を出さない
    /// </summary>
    public static readonly TimeSpan OfflineMinimum = TimeSpan.FromMinutes(10);

    /// <summary>
    /// 1試合で持ち帰るコア（先のステージほど多い）
    /// </summary>
    public static int ForBattle(BattleResult result) =>
        (int)((result.Kills / KILLS_PER_CORE + result.Bosses * BOSS_CORES + result.ThreatLevel * THREAT_CORES)
            * StageCatalog.Get(result.Stage).CoreMultiplier);

    /// <summary>
    /// これまでの戦果のぶんのコア（コアがなかった頃のセーブを引き継ぐとき）
    /// </summary>
    public static int ForTotals(PlayRecords records) =>
        (int)Math.Clamp(records.TotalKills / KILLS_PER_CORE + (long)records.TotalBosses * BOSS_CORES, 0L, int.MaxValue);

    /// <summary>
    /// 普段の稼ぎを、今回の試合で更新する
    /// </summary>
    public static float NextEarnRate(float current, int cores, float seconds)
    {
        // 短すぎる試合で大きく振れないよう、30秒は戦ったものとして数える
        float rate = cores / (Math.Max(seconds, 30f) / 60f);
        return current <= 0f ? rate : current * 0.7f + rate * 0.3f;
    }

    /// <summary>
    /// 留守中の報酬（出すものがなければ null。時計が戻っているときも出さない）
    /// </summary>
    public static OfflineReward? ForAway(DateTimeOffset? lastSeen, DateTimeOffset now, float earnRate)
    {
        if (lastSeen is not DateTimeOffset last || now - last < OfflineMinimum)
        {
            return null;
        }
        TimeSpan away = now - last < OfflineLimit ? now - last : OfflineLimit;
        int cores = (int)(away.TotalMinutes * earnRate * OFFLINE_RATE);
        return cores > 0 ? new OfflineReward(away, cores) : null;
    }
}
