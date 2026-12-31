namespace EternalJourney.BattleUI.State;

using System.Linq;

/// <summary>
/// 1分間に積み上げたダメージの段階（0 から。高いほど目立たせる）
/// </summary>
public static class DamageLevel
{
    /// <summary>
    /// 段階 1 から順に、上がるのに必要なダメージ
    /// </summary>
    private static readonly float[] Thresholds = { 500f, 1000f, 2000f, 4000f, 7000f };

    /// <summary>
    /// いちばん高い段階
    /// </summary>
    public static int Max => Thresholds.Length;

    /// <summary>
    /// 積み上げたダメージに応じた段階
    /// </summary>
    public static int Of(float damage) => Thresholds.Count(threshold => damage >= threshold);
}
