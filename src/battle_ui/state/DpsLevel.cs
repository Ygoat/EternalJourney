namespace EternalJourney.BattleUI.State;

/// <summary>
/// DPS の高さの段階（0 から。高いほど目立たせる）
/// </summary>
public static class DpsLevel
{
    /// <summary>
    /// 段階 1 から順に、上がるのに必要な DPS
    /// </summary>
    private static readonly float[] Thresholds = { 20f, 40f, 70f, 110f, 160f };

    /// <summary>
    /// 下がるときの基準（境目の近くで、段階が行ったり来たりしないようにする）
    /// </summary>
    private const float KEEP_RATE = 0.8f;

    /// <summary>
    /// いちばん高い段階
    /// </summary>
    public static int Max => Thresholds.Length;

    /// <summary>
    /// DPS に応じた段階
    /// </summary>
    /// <param name="dps">今の DPS</param>
    /// <param name="current">今の段階</param>
    public static int Of(float dps, int current)
    {
        int level = 0;
        while (level < Thresholds.Length && dps >= Thresholds[level] * (level < current ? KEEP_RATE : 1f))
        {
            level++;
        }
        return level;
    }
}
