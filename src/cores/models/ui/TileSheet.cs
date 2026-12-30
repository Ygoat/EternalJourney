namespace EternalJourney.Cores.Models.Ui;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Skill;

/// <summary>
/// 選択画面に並べるタイル1枚
/// </summary>
/// <param name="Name">名前</param>
/// <param name="IconPath">アイコン</param>
/// <param name="Locked">まだ解放していないか</param>
/// <param name="Tone">効果の系統（アイコンの色）</param>
public readonly record struct TileView(string Name, string IconPath, bool Locked = false, EffectTone Tone = EffectTone.None);

/// <summary>
/// タブの表示（どのタブを開き、どのタイルを見せるか）
/// </summary>
/// <param name="Active">開いているタブ</param>
/// <param name="Labels">タブの文字（選んでいる数つき）</param>
/// <param name="Visible">タイルごとに、いま見せるか</param>
/// <param name="Marks">タブごとの印（中に相性のよいタイルがある）</param>
public sealed record TabView(int Active, IReadOnlyList<string> Labels, IReadOnlyList<bool> Visible, IReadOnlyList<MarkTone> Marks);

/// <summary>
/// タブで分けたタイルの一覧（武器・スキル・SPスキルの選択画面で共通）
/// </summary>
/// <param name="Tiles">すべてのタイル</param>
/// <param name="Tabs">タブの名前</param>
/// <param name="TabOf">タイルごとの、入っているタブ</param>
public sealed record TileSheet(IReadOnlyList<TileView> Tiles, IReadOnlyList<string> Tabs, IReadOnlyList<int> TabOf)
{
    /// <summary>
    /// 並び順のある分類から作る
    /// </summary>
    public static TileSheet Create<T, TGroup>(
        IReadOnlyList<T> items, IReadOnlyList<TGroup> groups, Func<T, TGroup> groupOf, Func<TGroup, string> nameOf, Func<T, TileView> toTile) =>
        new(items.Select(toTile).ToArray(),
            groups.Select(nameOf).ToArray(),
            items.Select(item => groups.ToList().IndexOf(groupOf(item))).ToArray());

    /// <summary>
    /// 長い日本語の名前を、字種（カタカナとそれ以外）の境目で2行に分ける（「貫通レーザー」→「貫通／レーザー」）
    /// </summary>
    /// <param name="name">名前</param>
    /// <param name="maxChars">1行に入る文字数。これ以下ならそのまま返す</param>
    public static string BreakName(string name, int maxChars)
    {
        if (name.Length <= maxChars)
        {
            return name;
        }
        for (int i = 1; i < name.Length; i++)
        {
            if (IsKatakana(name[i]) != IsKatakana(name[i - 1]))
            {
                return $"{name[..i]}\n{name[i..]}";
            }
        }
        return name;
    }

    private static bool IsKatakana(char c) => c is >= '\u30A0' and <= '\u30FF';

    /// <summary>
    /// タブを開いたときの表示
    /// </summary>
    /// <param name="active">開くタブ</param>
    /// <param name="selected">タイルごとに選んでいる数（タブの文字に出す。同じ武器を2つ積むと2）</param>
    /// <param name="marks">タイルごとの印（省くと、タブに印を付けない）</param>
    public TabView Show(int active, Func<int, int> selected, IReadOnlyList<TileMark>? marks = null)
    {
        string[] labels = Tabs.Select((name, tab) =>
        {
            int count = TabOf.Select((t, i) => t == tab ? selected(i) : 0).Sum();
            return count > 0 ? $"{name} {count}" : name;
        }).ToArray();
        return new TabView(active, labels, TabOf.Select(tab => tab == active).ToArray(),
            Tabs.Select((_, tab) => marks is null
                ? MarkTone.None
                : marks.Where((mark, i) => TabOf[i] == tab && mark.Stands).Select(mark => mark.Tone).FirstOrDefault()).ToArray());
    }
}
