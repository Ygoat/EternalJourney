namespace EternalJourney.Cores.Utils;

using System;

/// <summary>
/// 秒数を画面に出す時間の表記に変換する
/// </summary>
public static class TimeText
{
    /// <summary>
    /// 分:秒（1時間以上なら 時:分:秒）。端数の秒は切り捨てる
    /// </summary>
    public static string Format(double seconds)
    {
        long total = (long)Math.Max(0, Math.Floor(seconds));
        long hours = total / 3600;
        long minutes = total / 60 % 60;
        long secs = total % 60;
        return hours > 0 ? $"{hours}:{minutes:00}:{secs:00}" : $"{minutes:00}:{secs:00}";
    }
}
