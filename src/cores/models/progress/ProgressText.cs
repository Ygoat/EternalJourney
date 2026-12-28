namespace EternalJourney.Cores.Models.Progress;

using System;
using System.Globalization;
using EternalJourney.Cores.Models.Ui;

/// <summary>
/// 進み具合まわりの表示用の文字
/// </summary>
public static class ProgressText
{
    /// <summary>
    /// コアの数（3桁ごとに区切る）
    /// </summary>
    public static string Cores(long cores) => cores.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>
    /// 選択画面で、まだ解放していないものを押したときの案内
    /// </summary>
    public static InfoEntry Locked(string id)
    {
        ProgressItem item = ProgressCatalog.Find(id) ?? throw new ArgumentOutOfRangeException(nameof(id), id, "未定義の項目");
        return new InfoEntry(
            "LOCKED / 未解放",
            item.Name,
            item.Trait,
            $"{item.Description}\n格納庫（Hangar）でコアを使うと解放できる。",
            new[] { new InfoStat("コア", Cores(item.UnlockPrice)) },
            item.IconPath);
    }

    /// <summary>
    /// 留守にしていた時間（例: 3時間20分）
    /// </summary>
    public static string Away(TimeSpan time) =>
        time.TotalHours >= 1.0
            ? time.Minutes > 0 ? $"{(int)time.TotalHours}時間{time.Minutes}分" : $"{(int)time.TotalHours}時間"
            : $"{(int)time.TotalMinutes}分";
}
