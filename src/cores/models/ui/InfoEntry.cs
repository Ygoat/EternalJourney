namespace EternalJourney.Cores.Models.Ui;

using System;
using System.Collections.Generic;
using EternalJourney.Cores.Models.Skill;

/// <summary>
/// 説明パネルの数値欄（ラベルと値の組）
/// </summary>
/// <param name="Label">項目名（例: CT）</param>
/// <param name="Value">値（例: 15s）</param>
public readonly record struct InfoStat(string Label, string Value);

/// <summary>
/// 数値欄の並べ方
/// </summary>
public enum StatLayout
{
    /// <summary>
    /// 文字の長さに合わせて左から詰め、入りきらなければ折り返す
    /// </summary>
    Flow,

    /// <summary>
    /// 決まった大きさの枠に並べる（項目を切り替えても、枠の位置と大きさが変わらない）
    /// </summary>
    Table,
}

/// <summary>
/// 説明パネルに並べる1項目分の表示内容（表示用の文字列はロジック側で組み立てる）
/// </summary>
/// <param name="Caption">見出しの上に出す小さな分類（例: SLOT 1 / 左上）</param>
/// <param name="Title">見出し</param>
/// <param name="Tag">見出しの右に出す特性タグ（空なら表示しない）</param>
/// <param name="Body">本文（空なら表示しない）</param>
/// <param name="Stats">数値欄</param>
/// <param name="IconPath">見出しの横に大きく出すアイコン（空なら出さない）</param>
/// <param name="Tone">効果の系統（アイコンとタグの色）</param>
/// <param name="Layout">数値欄の並べ方</param>
public sealed record InfoEntry(string Caption, string Title, string Tag, string Body, IReadOnlyList<InfoStat> Stats, string IconPath = "",
    EffectTone Tone = EffectTone.None, StatLayout Layout = StatLayout.Flow)
{
    /// <summary>
    /// 何も選んでいないときの案内
    /// </summary>
    public static InfoEntry Guide(string title, string body) =>
        new("BRIEFING", title, "", body, Array.Empty<InfoStat>());
}
