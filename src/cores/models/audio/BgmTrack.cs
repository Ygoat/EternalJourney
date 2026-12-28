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
    /// 小惑星帯のバトル
    /// </summary>
    Battle,

    /// <summary>
    /// ボス戦
    /// </summary>
    Boss,

    /// <summary>
    /// 星雲のバトル
    /// </summary>
    Nebula,

    /// <summary>
    /// 廃船の墓場のバトル
    /// </summary>
    Graveyard,

    /// <summary>
    /// 敵要塞のバトル
    /// </summary>
    Fortress,
}
