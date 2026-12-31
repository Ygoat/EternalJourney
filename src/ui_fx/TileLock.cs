namespace EternalJourney.UiFx;

using Godot;

/// <summary>
/// まだ解放していないタイルの見た目（格納庫の戸を閉め、絵と文字を暗くし、鍵を重ねる）
/// </summary>
public static class TileLock
{
    private const string LOCK_ICON = "res://assets/pixel/ui/lock.png";

    private const string BADGE_NAME = "LockBadge";

    /// <summary>
    /// タイルの角との間（px）
    /// </summary>
    private const int MARGIN = 10;

    /// <summary>
    /// 開いている区画と、戸の閉まった区画のテーマ
    /// </summary>
    private const string OPEN_STYLE = "BayButton";

    private const string SHUT_STYLE = "BayShutter";

    private static readonly Color DimIcon = new(0.3f, 0.35f, 0.5f);

    private static readonly Color DimText = new(0.55f, 0.6f, 0.75f);

    /// <summary>
    /// 重ねるときに暗くする色の名前（ボタンの状態ごと）
    /// </summary>
    private static readonly string[] States = { "normal", "hover", "pressed", "hover_pressed", "focus" };

    /// <summary>
    /// 鍵を付ける／外す
    /// </summary>
    /// <param name="button">タイル</param>
    /// <param name="locked">まだ解放していないか</param>
    /// <param name="right">鍵を右上に置くか（左上にほかのアイコンを出す画面で使う）</param>
    public static void Apply(Button button, bool locked, bool right = false)
    {
        Node? badge = button.GetNodeOrNull(BADGE_NAME);
        if (!locked)
        {
            if (badge != null)
            {
                button.RemoveChild(badge);
                badge.QueueFree();
                SetDim(button, false);
                button.ThemeTypeVariation = OPEN_STYLE;
            }
            return;
        }
        if (badge != null)
        {
            return;
        }
        SetDim(button, true);
        button.ThemeTypeVariation = SHUT_STYLE;
        var icon = new TextureRect
        {
            Name = BADGE_NAME,
            Texture = GD.Load<Texture2D>(LOCK_ICON),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        button.AddChild(icon);
        icon.SetAnchorsAndOffsetsPreset(
            right ? Control.LayoutPreset.TopRight : Control.LayoutPreset.TopLeft, Control.LayoutPresetMode.Minsize, MARGIN);
    }

    private static void SetDim(Button button, bool dim)
    {
        foreach (string state in States)
        {
            string icon = $"icon_{state}_color";
            string font = state == "normal" ? "font_color" : $"font_{state}_color";
            if (dim)
            {
                button.AddThemeColorOverride(icon, DimIcon);
                button.AddThemeColorOverride(font, DimText);
            }
            else
            {
                button.RemoveThemeColorOverride(icon);
                button.RemoveThemeColorOverride(font);
            }
        }
    }
}
