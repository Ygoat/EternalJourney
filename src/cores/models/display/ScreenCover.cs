namespace EternalJourney.Cores.Models.Display;

/// <summary>
/// 画面を切り替えるときの隠し方
/// </summary>
public enum ScreenCover
{
    /// <summary>
    /// 黒へ暗転する（タイトルとの行き来）
    /// </summary>
    Black,

    /// <summary>
    /// 格納庫の扉が上下から閉まる（選択画面どうしの行き来）
    /// </summary>
    Door,
}
