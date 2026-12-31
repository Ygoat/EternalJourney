namespace EternalJourney.UiFx;

using EternalJourney.Cores.Models.Ui;
using Godot;

/// <summary>
/// タイルの印の見た目（相性のよいものは色枠と札か★、効かないものは暗くする）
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
    private const int FONT_SIZE = 22;

    /// <summary>
    /// 右上の角に置く文字のサイズ
    /// </summary>
    private const int CORNER_FONT_SIZE = 32;

    /// <summary>
    /// 右上の角に置く文字の色（印の種類によらず同じ）
    /// </summary>
    private static readonly Color CornerColor = new(1f, 0.86f, 0.2f);

    /// <summary>
    /// 右上の角との間（px）
    /// </summary>
    private const int CORNER_MARGIN = 6;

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
        int border = mark.Place == MarkPlace.Badge ? BORDER : 0;
        frame.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            DrawCenter = false,
            BorderColor = color,
            BorderWidthLeft = border,
            BorderWidthTop = border,
            BorderWidthRight = border,
            BorderWidthBottom = border,
            AntiAliasing = false,
        });
        button.AddChild(frame);
        frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if (mark.Text.Length == 0)
        {
            return;
        }
        if (mark.Place == MarkPlace.Badge)
        {
            frame.AddChild(Badge(mark.Text, color));
            return;
        }
        Label corner = Corner(mark.Text);
        frame.AddChild(corner);
        corner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, Control.LayoutPresetMode.Minsize, CORNER_MARGIN);
    }

    /// <summary>
    /// 右上の角に置く文字（どの背景でも読めるよう、濃い縁を付ける）
    /// </summary>
    private static Label Corner(string text)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", CORNER_FONT_SIZE);
        label.AddThemeColorOverride("font_color", CornerColor);
        label.AddThemeColorOverride("font_outline_color", new Color(0.04f, 0.06f, 0.14f));
        label.AddThemeConstantOverride("outline_size", 8);
        return label;
    }

    /// <summary>
    /// 色の付いた札（タイルの左上に置く）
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
