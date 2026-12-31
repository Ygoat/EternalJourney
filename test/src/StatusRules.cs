namespace EternalJourney.Common.StatusEffect.Domain;

using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Repositories;

/// <summary>
/// 状態異常のルールを確かめるための設定。必要な蓄積量は遊びやすさに合わせて変わるので、切りのよい値に固定する
/// （ほかの値は実際の設定のまま）
/// </summary>
public static class StatusRules
{
    /// <summary>
    /// Lv2 が 40、Lv3 が 100 の設定
    /// </summary>
    public static StatusConfig Config { get; } = Create(StatusConfigReader.Load());

    private static StatusConfig Create(StatusConfig config) => config with
    {
        Gauge = config.Gauge with { Lv2Threshold = 40f, Lv3Threshold = 100f, ArmorBreakMinMultiplier = 0.5f },
        Infection = config.Infection with { DeathValue = 60f },
        Profiles = config.Profiles with
        {
            Normal = config.Profiles.Normal with { SustainRest = 3f },
            Boss = config.Profiles.Boss with { Lv3ThresholdMax = 200f, ControlValueMax = 99f },
        },
    };
}
