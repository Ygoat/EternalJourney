namespace EternalJourney.Cores.Models.Audio;

/// <summary>
/// BGM の種類
/// </summary>
public enum BgmTrack
{
    /// <summary>
    /// 無音
    /// </summary>
    None,

    /// <summary>
    /// タイトル・選択画面
    /// </summary>
    Title,

    /// <summary>
    /// 通常のバトル
    /// </summary>
    Battle,

    /// <summary>
    /// ボス戦
    /// </summary>
    Boss,
}
