namespace EternalJourney.BattleUI;

using System;

/// <summary>
/// 縦に並べたアイコンのうち、一度に見せる範囲の計算（1行ずつの区切りで見せ、途中で切れたアイコンを残さない）
/// </summary>
/// <param name="IconSize">アイコンの高さ（px）</param>
/// <param name="Gap">アイコンの間隔（px）</param>
/// <param name="Height">使える高さ（px）</param>
/// <param name="ButtonHeight">▲▼ボタン1つの高さ（px）</param>
public readonly record struct IconWindow(float IconSize, float Gap, float Height, float ButtonHeight)
{
    /// <summary>
    /// 1行ぶんの送り幅
    /// </summary>
    public float RowHeight => IconSize + Gap;

    /// <summary>
    /// 収まりきらず、▲▼ボタンが要るか
    /// </summary>
    public bool Overflows(int count) => HeightOf(count) > Height;

    /// <summary>
    /// 一度に見せる行数（▲▼を出すときは、その場所を空ける）
    /// </summary>
    public int VisibleRows(int count) => Overflows(count)
        ? Math.Max(1, (int)MathF.Floor((Height - (2f * (ButtonHeight + Gap)) + Gap) / RowHeight))
        : count;

    /// <summary>
    /// アイコンを見せる範囲の高さ
    /// </summary>
    public float VisibleHeight(int count) => HeightOf(VisibleRows(count));

    /// <summary>
    /// いちばん上に見せられる行の、最後の番号
    /// </summary>
    public int LastTop(int count) => count - VisibleRows(count);

    /// <summary>
    /// 1回押したときに送る行数（つながりが分かるよう、1行は残す）
    /// </summary>
    public int PageRows(int count) => Math.Max(1, VisibleRows(count) - 1);

    /// <summary>
    /// 指定したアイコンが見える位置まで、最小限だけ送ったときの、いちばん上の行
    /// </summary>
    public int TopToShow(int index, int top, int count) =>
        Math.Clamp(Math.Min(Math.Max(top, index - VisibleRows(count) + 1), index), 0, LastTop(count));

    private float HeightOf(int rows) => rows > 0 ? (rows * RowHeight) - Gap : 0f;
}
