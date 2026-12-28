namespace EternalJourney.App.Domain;

using System;
using EternalJourney.Cores.Models.Progress;

/// <summary>
/// テスト用の進み具合
/// </summary>
public static class TestProgress
{
    /// <summary>
    /// 始めたばかり（最初から使えるものだけ）
    /// </summary>
    public static ProgressRepo Fresh(ProgressData? data = null, TimeProvider? clock = null)
    {
        var saveRepo = new SaveRepo();
        saveRepo.SetProgress(data ?? new ProgressData());
        return new ProgressRepo(saveRepo, new AppRepo(), clock);
    }

    /// <summary>
    /// 何でも選べる（デバッグモード）
    /// </summary>
    public static ProgressRepo Everything()
    {
        var appRepo = new AppRepo();
        appRepo.StartDebugMode();
        return new ProgressRepo(new SaveRepo(), appRepo);
    }

    /// <summary>
    /// 好きな時刻を指せる時計
    /// </summary>
    public sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
