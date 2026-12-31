namespace EternalJourney.UiFx;

using Godot;

/// <summary>
/// タイルの名前を下端のラベルとして置く。
/// 絵を上に置いたボタンは文字の高さを2重に取るため、ボタンの文字のままだとタイルが縦に伸びてしまう
/// </summary>
public static class TileName
{
    /// <summary>
    /// 下端から離す距離（px。下端の黄色い縞に重ねない）
    /// </summary>
    private const float BOTTOM = 16f;

    private static readonly Color LockedColor = new(0.55f, 0.6f, 0.75f);

    /// <summary>
    /// 名前を付ける（ボタンをツリーに足したあとで呼ぶ）
    /// </summary>
    /// <param name="tile">タイル</param>
    /// <param name="text">名前</param>
    /// <param name="fontSize">文字サイズ</param>
    /// <param name="locked">まだ解放していないか</param>
    /// <param name="below">下に空けておく高さ（px）</param>
    public static Label Add(Button tile, string text, int fontSize, bool locked, float below = 0f)
    {
        var name = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        name.AddThemeFontSizeOverride("font_size", fontSize);
        if (locked)
        {
            name.AddThemeColorOverride("font_color", LockedColor);
        }
        tile.AddChild(name);
        name.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        name.OffsetTop -= BOTTOM + below;
        name.OffsetBottom -= BOTTOM + below;
        return name;
    }
}
