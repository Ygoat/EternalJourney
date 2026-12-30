namespace EternalJourney.Cores.Repositories;

using EternalJourney.Cores.Helpers;
using EternalJourney.Cores.Models.Status;

/// <summary>
/// 状態異常の設定の読み込み
/// </summary>
public static class StatusConfigReader
{
    private const string FILE_PATH = "res://data/masters/StatusConfig.json";

    private static StatusConfig? _cached;

    /// <summary>
    /// 設定を読み込む（2回目からは読み込み済みのものを返す）
    /// </summary>
    public static StatusConfig Load() => _cached ??= GDJsonHelper.JsonMap<StatusConfig>(FILE_PATH);
}
