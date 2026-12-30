namespace EternalJourney.Cores.Utils;

using System;
using System.Collections.Generic;

/// <summary>
/// 一覧の中の番号を探す
/// </summary>
public static class CatalogIndex
{
    /// <summary>
    /// 条件に合う最初の番号（なければ -1）
    /// </summary>
    public static int IndexWhere<T>(this IReadOnlyList<T> items, Func<T, bool> match)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (match(items[i]))
            {
                return i;
            }
        }
        return -1;
    }
}
