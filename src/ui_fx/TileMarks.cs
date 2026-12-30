namespace EternalJourney.UiFx;

using EternalJourney.Cores.Models.Ui;
using Godot;

/// <summary>
/// タイルの印の見た目（相性のよいものは色枠と札、効かないものは暗くする）
/// </summary>
public static class TileMarks
{
    private const string FRAME_NAME = "MarkFrame";

    /// <summary>
    /// 効かないタイルの暗さ
    /// </summary>
    private static readonly Color Dimmed = new(0.5f, 0.52f, 0.62f);

    /// <summary>
    /// 枠の太さ（px。2px が1ドット）
    /// </summary>
    private const int BORDER = 4;

    /// <summary>
    /// 札の文字サイズ
    /// </summary>
    private const int FONT_SIZE = 15;

    /// <summary>
    /// 印を付け替える
    /// </summary>
    public static void Apply(Button button, TileMark mark)
    {
        button.Modulate = mark.Tone == MarkTone.Weak ? Dimmed : Colors.White;
        if (button.GetNodeOrNull(FRAME_NAME) is Node old)
        {
            button.RemoveChild(old);
            old.QueueFree();
        }
        if (!mark.Stands)
        {
            return;
        }
        Color color = EffectColors.Of(mark.Tone);
        var frame = new Panel { Name = FRAME_NAME, MouseFilter = Control.MouseFilterEnum.Ignore };
        frame.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            DrawCenter = false,
            BorderColor = color,
            BorderWidthLeft = BORDER,
            BorderWidthTop = BORDER,
            BorderWidthRight = BORDER,
            BorderWidthBottom = BORDER,
            AntiAliasing = false,
        });
        button.AddChild(frame);
        frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if (mark.Text.Length > 0)
        {
            frame.AddChild(Badge(mark.Text, color));
        }
    }

    /// <summary>
    /// 色の付いた札（タイルの左上に置く。右上には選択中の灯が点く）
    /// </summary>
    public static Label Badge(string text, Color color)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", FONT_SIZE);
        label.AddThemeColorOverride("font_color", new Color(0.04f, 0.06f, 0.14f));
        // 小さな文字がつぶれないよう、テーマの縁取りを外す
        label.AddThemeConstantOverride("outline_size", 0);
        label.AddThemeStyleboxOverride("normal", new StyleBoxFlat
        {
            BgColor = color,
            ContentMarginLeft = 6f,
            ContentMarginRight = 6f,
            ContentMarginTop = 0f,
            ContentMarginBottom = 2f,
            AntiAliasing = false,
        });
        return label;
    }
}
