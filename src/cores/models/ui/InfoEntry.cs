namespace EternalJourney.Cores.Models.Ui;

using System;
using System.Collections.Generic;

/// <summary>
/// 説明パネルの数値欄（ラベルと値の組）
/// </summary>
/// <param name="Label">項目名（例: CT）</param>
/// <param name="Value">値（例: 15s）</param>
public readonly record struct InfoStat(string Label, string Value);

/// <summary>
/// 説明パネルに並べる1項目分の表示内容（表示用の文字列はロジック側で組み立てる）
/// </summary>
/// <param name="Caption">見出しの上に出す小さな分類（例: SLOT 1 / 左上）</param>
/// <param name="Title">見出し</param>
/// <param name="Tag">見出しの右に出す特性タグ（空なら表示しない）</param>
/// <param name="Body">本文（空なら表示しない）</param>
/// <param name="Stats">数値欄</param>
/// <param name="IconPath">見出しの横に大きく出すアイコン（空なら出さない）</param>
public sealed record InfoEntry(string Caption, string Title, string Tag, string Body, IReadOnlyList<InfoStat> Stats, string IconPath = "")
{
    /// <summary>
    /// 何も選んでいないときの案内
    /// </summary>
    public static InfoEntry Guide(string title, string body) =>
        new("BRIEFING", title, "", body, Array.Empty<InfoStat>());
}
