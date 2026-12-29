namespace EternalJourney.Cores.Models.Ships;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// 船の種類
/// </summary>
public enum ShipType
{
    /// <summary>
    /// 標準型
    /// </summary>
    Standard,

    /// <summary>
    /// 重装型（硬いが、連射が遅い）
    /// </summary>
    Heavy,

    /// <summary>
    /// 強襲型（攻撃的だが、もろい）
    /// </summary>
    Assault,
}

/// <summary>
/// 船の定義
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Name">表示名</param>
/// <param name="Trait">特性名</param>
/// <param name="Description">説明文</param>
/// <param name="Bonus">標準型との差（研究と同じ強化値で表す。負の値は弱くなる）</param>
/// <param name="SpritePath">バトル中の絵（法線つき）</param>
/// <param name="GlowPath">発光部分の絵</param>
/// <param name="IconPath">選択画面に出す絵</param>
/// <param name="ModelPath">出撃ムービーの立体モデル</param>
public sealed record ShipDefinition(
    ShipType Type,
    string Name,
    string Trait,
    string Description,
    ResearchBonus Bonus,
    string SpritePath,
    string GlowPath,
    string IconPath,
    string ModelPath);

/// <summary>
/// 船のマスタ
/// </summary>
public static class ShipCatalog
{
    /// <summary>
    /// 強化も研究もないときの最大HP
    /// </summary>
    public const float BASE_MAX_HP = 500f;

    /// <summary>
    /// 船の一覧（格納庫の並び順）
    /// </summary>
    public static readonly IReadOnlyList<ShipDefinition> All = new[]
    {
        Define(ShipType.Standard, "標準型", "バランス", "癖のない万能の船", default, ""),
        Define(ShipType.Heavy, "重装型", "重装甲", "最大HP +250、装甲 +15。そのかわり連射が 15% 遅い",
            new ResearchBonus { ShipMaxHp = 250f, ShipDef = 15f, FireIntervalReduction = -0.15f }, "_heavy"),
        Define(ShipType.Assault, "強襲型", "高火力", "全ダメージ +25%、連射 +10%。そのかわり最大HP -150",
            new ResearchBonus { AtkRate = 0.25f, FireIntervalReduction = 0.10f, ShipMaxHp = -150f }, "_assault"),
    };

    private static ShipDefinition Define(ShipType type, string name, string trait, string description, ResearchBonus bonus, string suffix) =>
        new(type, name, trait, description, bonus,
            $"res://assets/pixel/ship{suffix}.tres",
            $"res://assets/pixel/ship{suffix}_g.png",
            $"res://assets/pixel/ui/ship{suffix}.png",
            $"res://assets/launch/ship{suffix}.glb");

    /// <summary>
    /// 種類から定義を取得する
    /// </summary>
    public static ShipDefinition Get(ShipType type) =>
        All.FirstOrDefault(ship => ship.Type == type)
        ?? throw new ArgumentOutOfRangeException(nameof(type), type, "未定義の船");
}
