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
/// <param name="BadgePath">左上に添える小さなアイコン（武器の状態異常。空なら出さない）</param>
public readonly record struct TileView(
    string Name, string IconPath, bool Locked = false, EffectTone Tone = EffectTone.None, string BadgePath = "");

/// <summary>
/// 開いている場所（どのタブの、何ページ目か）
/// </summary>
/// <param name="Tab">タブ</param>
/// <param name="Page">ページ（0 から数える）</param>
public readonly record struct TilePlace(int Tab, int Page = 0);

/// <summary>
/// タブの表示（どのタブの何ページ目を開き、どのタイルを見せるか）
/// </summary>
/// <param name="Active">開いているタブ</param>
/// <param name="Labels">タブの文字（選んでいる数つき）</param>
/// <param name="Visible">タイルごとに、いま見せるか</param>
/// <param name="Marks">タブごとの印（中に相性のよいタイルがある）</param>
/// <param name="Page">開いているページ</param>
/// <param name="Pages">開いているタブのページ数</param>
public sealed record TabView(
    int Active, IReadOnlyList<string> Labels, IReadOnlyList<bool> Visible, IReadOnlyList<MarkTone> Marks, int Page, int Pages);

/// <summary>
/// タブで分けたタイルの一覧（武器・スキル・SPスキル・クルーの選択画面で共通）
/// </summary>
/// <param name="Tiles">すべてのタイル</param>
/// <param name="Tabs">タブの名前</param>
/// <param name="TabOf">タイルごとの、入っているタブ</param>
public sealed record TileSheet(IReadOnlyList<TileView> Tiles, IReadOnlyList<string> Tabs, IReadOnlyList<int> TabOf)
{
    /// <summary>
    /// 1ページに並べる数（3列×2段。押しやすく、名前が読める大きさを優先する）
    /// </summary>
    public const int PER_PAGE = 6;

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
    /// タブのページ数
    /// </summary>
    public int PagesOf(int tab) => Math.Max(1, (TabOf.Count(t => t == tab) + PER_PAGE - 1) / PER_PAGE);

    /// <summary>
    /// タイルが載っている場所
    /// </summary>
    public TilePlace PlaceOf(int tile) => new(TabOf[tile], OrderInTab(tile) / PER_PAGE);

    /// <summary>
    /// ページを送った先（端まで来たら反対の端へ回る）
    /// </summary>
    public TilePlace Turn(TilePlace place, int step)
    {
        int pages = PagesOf(place.Tab);
        return place with { Page = (((place.Page + step) % pages) + pages) % pages };
    }

    /// <summary>
    /// タブを開いたときの表示
    /// </summary>
    /// <param name="place">開く場所</param>
    /// <param name="selected">タイルごとに選んでいる数（タブの文字に出す。同じ武器を2つ積むと2）</param>
    /// <param name="marks">タイルごとの印（省くと、タブに印を付けない）</param>
    public TabView Show(TilePlace place, Func<int, int> selected, IReadOnlyList<TileMark>? marks = null)
    {
        string[] labels = Tabs.Select((name, tab) =>
        {
            int count = TabOf.Select((t, i) => t == tab ? selected(i) : 0).Sum();
            return count > 0 ? $"{name} {count}" : name;
        }).ToArray();
        return new TabView(place.Tab, labels, Enumerable.Range(0, Tiles.Count).Select(i => PlaceOf(i) == place).ToArray(),
            Tabs.Select((_, tab) => marks is null
                ? MarkTone.None
                : marks.Where((mark, i) => TabOf[i] == tab && mark.Stands).Select(mark => mark.Tone).FirstOrDefault()).ToArray(),
            place.Page, PagesOf(place.Tab));
    }

    /// <summary>
    /// 同じタブの中で、前から何番目か
    /// </summary>
    private int OrderInTab(int tile) => TabOf.Take(tile).Count(tab => tab == TabOf[tile]);
}
