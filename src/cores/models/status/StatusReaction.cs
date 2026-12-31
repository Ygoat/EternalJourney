namespace EternalJourney.Cores.Models.Status;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 反応（2つの属性の組み合わせで起きる効果）
/// </summary>
public enum StatusReaction
{
    /// <summary>熱衝撃（対象に大ダメージ）</summary>
    ThermalShock,

    /// <summary>爆燃（範囲ダメージ）</summary>
    Deflagration,

    /// <summary>粉砕（次の一撃が強くなる）</summary>
    Shatter,

    /// <summary>停止（移動も射撃もできず、受けるダメージが増える）</summary>
    Halt,

    /// <summary>暴発（燃焼の自損が増える）</summary>
    Misfire,

    /// <summary>延焼（燃焼の自損が防御を無視する）</summary>
    Spreadfire,

    /// <summary>浸透（腐食のゲージが減らない）</summary>
    Permeation,

    /// <summary>電解（腐食のダメージ間隔が短くなる）</summary>
    Electrolysis,

    /// <summary>崩壊（動くたびにダメージを受ける）</summary>
    Collapse,

    /// <summary>漏電（被弾時、周囲の敵に、その敵の最大 HP の割合で放電する）</summary>
    Leakage,
}

/// <summary>
/// 反応の定義
/// </summary>
/// <param name="Reaction">反応</param>
/// <param name="First">組になる属性</param>
/// <param name="Second">組になる属性</param>
/// <param name="Detonates">起爆型（両方が Lv3 になった瞬間に1回起きる）か。false なら継続型</param>
/// <param name="Name">表示名</param>
/// <param name="Detail">くわしい説明（数値は data/masters/StatusConfig.json と合わせる。ずれるとテストが失敗する）</param>
public sealed record StatusReactionDefinition(
    StatusReaction Reaction, StatusElement First, StatusElement Second, bool Detonates, string Name, string Detail)
{
    /// <summary>
    /// その属性が組に入っているか
    /// </summary>
    public bool Has(StatusElement element) => First == element || Second == element;

    /// <summary>
    /// 組の相手の属性
    /// </summary>
    public StatusElement PartnerOf(StatusElement element) => First == element ? Second : First;
}

/// <summary>
/// 反応の一覧（掌握との組はどれも伝染になるため、ここには含めない）
/// </summary>
public static class StatusReactions
{
    /// <summary>
    /// 反応の数
    /// </summary>
    public const int COUNT = 10;

    /// <summary>
    /// すべての反応（<see cref="StatusReaction"/> の順）
    /// </summary>
    public static readonly IReadOnlyList<StatusReactionDefinition> All = new StatusReactionDefinition[]
    {
        new(StatusReaction.ThermalShock, StatusElement.Burn, StatusElement.Freeze, true, "熱衝撃",
            "両方がそろった瞬間に、状態異常の威力の30倍と、最大HPの100%のダメージを与える。"),
        new(StatusReaction.Deflagration, StatusElement.Corrosion, StatusElement.Burn, true, "爆燃",
            "両方がそろった瞬間に爆発し、まわりの敵ごと、状態異常の威力の15倍と、最大HPの40%のダメージを与える。"),
        new(StatusReaction.Shatter, StatusElement.Freeze, StatusElement.ArmorBreak, true, "粉砕",
            "5秒以内に当てた次の破甲の弾が4.5倍のダメージになり、最大HPの100%のダメージも与える。"),
        new(StatusReaction.Halt, StatusElement.Freeze, StatusElement.Shock, true, "停止",
            "5秒間、移動も射撃もできなくし、受けるダメージを5倍にする。ボスは射撃だけが止まる。"),
        new(StatusReaction.Misfire, StatusElement.Burn, StatusElement.Shock, false, "暴発",
            "敵が撃つたびに受ける燃焼の自損が3倍になり、最大HPの45%も受ける。両方が Lv3 なら4.5倍と60%。"),
        new(StatusReaction.Spreadfire, StatusElement.Burn, StatusElement.ArmorBreak, false, "延焼",
            "燃焼の自損が防御を無視し、最大HPの80%も受ける。両方が Lv3 なら、自損が1.5倍と100%。"),
        new(StatusReaction.Permeation, StatusElement.Corrosion, StatusElement.Freeze, false, "浸透",
            "腐食のゲージが減らず、腐食のダメージのたびに最大HPの35%も受ける。両方が Lv3 なら、腐食が1.5倍と40%。"),
        new(StatusReaction.Electrolysis, StatusElement.Corrosion, StatusElement.Shock, false, "電解",
            "腐食のダメージの間隔が2分の1になり、そのたびに最大HPの12%も受ける。両方が Lv3 なら3分の1と14%。"),
        new(StatusReaction.Collapse, StatusElement.Corrosion, StatusElement.ArmorBreak, false, "崩壊",
            "敵が少し動くたびに、最大HPの40%のダメージを受ける。両方が Lv3 なら50%。"),
        new(StatusReaction.Leakage, StatusElement.Shock, StatusElement.ArmorBreak, false, "漏電",
            "攻撃を当てるたびに、まわりの敵3体まで放電し、最大HPの40%のダメージを与える。両方が Lv3 なら50%。"),
    };

    /// <summary>
    /// 起爆型の反応
    /// </summary>
    public static readonly IReadOnlyList<StatusReactionDefinition> Detonating = All.Where(d => d.Detonates).ToArray();

    /// <summary>
    /// 継続型の反応
    /// </summary>
    public static readonly IReadOnlyList<StatusReactionDefinition> Sustained = All.Where(d => !d.Detonates).ToArray();

    /// <summary>
    /// 反応の定義
    /// </summary>
    public static StatusReactionDefinition Get(StatusReaction reaction) => All[(int)reaction];

    /// <summary>
    /// 2つの属性で起きる反応（なければ null）
    /// </summary>
    public static StatusReactionDefinition? Between(StatusElement a, StatusElement b) =>
        a == b ? null : All.FirstOrDefault(d => d.Has(a) && d.Has(b));
}
