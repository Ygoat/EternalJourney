namespace EternalJourney.Cores.Models.Status;

/// <summary>
/// 状態異常の属性
/// </summary>
public enum StatusElement
{
    /// <summary>
    /// 腐食（継続ダメージ）
    /// </summary>
    Corrosion,

    /// <summary>
    /// 燃焼（射撃するたびに自損する）
    /// </summary>
    Burn,

    /// <summary>
    /// 凍結（移動が遅くなる）
    /// </summary>
    Freeze,

    /// <summary>
    /// 感電（発射レートが下がる）
    /// </summary>
    Shock,

    /// <summary>
    /// 破甲（防御が下がる）
    /// </summary>
    ArmorBreak,

    /// <summary>
    /// 掌握（照準がぶれ、誤射し、混乱する）
    /// </summary>
    Control,
}

/// <summary>
/// 属性の一覧と表示名
/// </summary>
public static class StatusElements
{
    /// <summary>
    /// 属性の数
    /// </summary>
    public const int COUNT = 6;

    /// <summary>
    /// 表示名
    /// </summary>
    public static string NameOf(StatusElement element) => element switch
    {
        StatusElement.Corrosion => "腐食",
        StatusElement.Burn => "燃焼",
        StatusElement.Freeze => "凍結",
        StatusElement.Shock => "感電",
        StatusElement.ArmorBreak => "破甲",
        StatusElement.Control => "掌握",
        _ => "",
    };

    /// <summary>
    /// アイコンの画像のパス
    /// </summary>
    public static string IconPathOf(StatusElement element) =>
        $"res://assets/pixel/fx/status_{element.ToString().ToLowerInvariant()}.tres";
}
