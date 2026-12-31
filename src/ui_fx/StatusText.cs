namespace EternalJourney.UiFx;

using System;
using System.Linq;
using System.Text.RegularExpressions;
using EternalJourney.Cores.Models.Status;
using Godot;

/// <summary>
/// 説明文の中の状態異常の名前に、その状態異常の色を付ける（色は戦闘中のアイコンや文字と同じ）
/// </summary>
public static class StatusText
{
    /// <summary>
    /// 状態異常の名前（「腐食レーザー」のような武器の名前の一部には付けない）
    /// </summary>
    private static readonly Regex Names = new(
        $"({string.Join("|", Enum.GetValues<StatusElement>().Select(StatusElements.NameOf))})(?!レーザー)", RegexOptions.Compiled);

    /// <summary>
    /// RichTextLabel に渡す文字列にする
    /// </summary>
    public static string Colorize(string text) =>
        Names.Replace(text.Replace("[", "[lb]"), match => $"[color=#{ColorOf(match.Value)!.Value.ToHtml(false)}]{match.Value}[/color]");

    /// <summary>
    /// 文字全体が状態異常の名前なら、その色（ちがえば null）
    /// </summary>
    public static Color? ColorOf(string text)
    {
        foreach (StatusElement element in Enum.GetValues<StatusElement>())
        {
            if (StatusElements.NameOf(element) == text)
            {
                return EffectColors.Of(element);
            }
        }
        return null;
    }
}
