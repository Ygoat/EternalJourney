namespace EternalJourney.Cores.Utils;

using System.Globalization;

/// <summary>
/// 桁の大きな数を K・M・B で短く表す（例: 12345 → 12.3K）
/// </summary>
public static class CompactNumber
{
    /// <summary>
    /// これより小さい数は、そのまま表す
    /// </summary>
    public const long THRESHOLD = 10_000;

    private static readonly (long Unit, string Suffix)[] Units =
    {
        (1_000_000_000, "B"),
        (1_000_000, "M"),
        (1_000, "K"),
    };

    /// <summary>
    /// 3桁ぶんを残して短くする（増えていないのに増えたように見えないよう、端数は切り捨てる）
    /// </summary>
    public static string Of(long value)
    {
        if (value < THRESHOLD)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
        foreach ((long unit, string suffix) in Units)
        {
            if (value < unit)
            {
                continue;
            }
            long hundredths = value / (unit / 100);
            string text = hundredths switch
            {
                >= 10_000 => (hundredths / 100).ToString(CultureInfo.InvariantCulture),
                >= 1_000 => (hundredths / 10 / 10m).ToString("0.0", CultureInfo.InvariantCulture),
                _ => (hundredths / 100m).ToString("0.00", CultureInfo.InvariantCulture),
            };
            return text + suffix;
        }
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
