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

    /// <summary>停止（移動も射撃もできない）</summary>
    Halt,

    /// <summary>暴発（燃焼の自損が増える）</summary>
    Misfire,

    /// <summary>延焼（燃焼の自損が防御を無視する）</summary>
    Spreadfire,

    /// <summary>浸透（腐食のゲージが減らない）</summary>
    Permeation,

    /// <summary>電解（腐食のダメージ間隔が短くなる）</summary>
    Electrolysis,

    /// <summary>崩壊（防御が永続で下がる）</summary>
    Collapse,

    /// <summary>漏電（被弾時、周囲の敵に放電する）</summary>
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
            "両方がそろった瞬間に、状態異常の威力の30倍のダメージを与える。"),
        new(StatusReaction.Deflagration, StatusElement.Corrosion, StatusElement.Burn, true, "爆燃",
            "両方がそろった瞬間に爆発し、まわりの敵ごと状態異常の威力の15倍のダメージを与える。"),
        new(StatusReaction.Shatter, StatusElement.Freeze, StatusElement.ArmorBreak, true, "粉砕",
            "3秒以内に当てた次の破甲の弾が、4.5倍のダメージになる。"),
        new(StatusReaction.Halt, StatusElement.Freeze, StatusElement.Shock, true, "停止",
            "3秒間、移動も射撃もできなくする。ボスは射撃だけが止まる。"),
        new(StatusReaction.Misfire, StatusElement.Burn, StatusElement.Shock, false, "暴発",
            "敵が撃つたびに受ける燃焼の自損が3倍になる。両方が Lv3 なら4.5倍。"),
        new(StatusReaction.Spreadfire, StatusElement.Burn, StatusElement.ArmorBreak, false, "延焼",
            "燃焼の自損が防御を無視する。両方が Lv3 なら、ダメージも1.5倍。"),
        new(StatusReaction.Permeation, StatusElement.Corrosion, StatusElement.Freeze, false, "浸透",
            "腐食のゲージが減らなくなる。両方が Lv3 なら、腐食のダメージも1.5倍。"),
        new(StatusReaction.Electrolysis, StatusElement.Corrosion, StatusElement.Shock, false, "電解",
            "腐食のダメージを受ける間隔が2分の1になる。両方が Lv3 なら3分の1。"),
        new(StatusReaction.Collapse, StatusElement.Corrosion, StatusElement.ArmorBreak, false, "崩壊",
            "3秒ごとに防御が5%ずつ下がり、元に戻らない（最大20%、ボスは10%）。両方が Lv3 なら7.5%ずつ。"),
        new(StatusReaction.Leakage, StatusElement.Shock, StatusElement.ArmorBreak, false, "漏電",
            "攻撃を当てるたびに、まわりの敵3体まで放電する。両方が Lv3 なら、放電の威力が1.5倍。"),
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
