namespace EternalJourney.Cores.Models.Display;

using System.Collections.Generic;

/// <summary>
/// 画面（ウィンドウ）の大きさ
/// </summary>
public enum WindowSize
{
    /// <summary>
    /// 起動したときの大きさ（project.godot の window_width_override と同じ）
    /// </summary>
    Small,
    Medium,
    Large,
    ExtraLarge,
    Fullscreen,
}

/// <summary>
/// 画面の大きさ1つ分
/// </summary>
/// <param name="Size">大きさ</param>
/// <param name="Name">ボタンに出す名前</param>
/// <param name="Width">幅（全画面では 0）</param>
/// <param name="Height">高さ（全画面では 0）</param>
public sealed record WindowSizeDefinition(WindowSize Size, string Name, int Width, int Height)
{
    /// <summary>
    /// 選んでいる大きさの表示
    /// </summary>
    public string Text => Width == 0 ? Name : $"{Width} x {Height}";

    /// <summary>
    /// ウィンドウの枠も含めて、使える広さに収まるか
    /// </summary>
    public bool Fits(int usableWidth, int usableHeight) =>
        Width <= usableWidth && Height + WindowSizes.TITLE_BAR <= usableHeight;
}

/// <summary>
/// 選べる画面の大きさの一覧
/// </summary>
public static class WindowSizes
{
    /// <summary>
    /// ウィンドウの上の枠の高さの見込み（px）
    /// </summary>
    public const int TITLE_BAR = 32;

    /// <summary>
    /// 小さい順の一覧（WindowSize の順）
    /// </summary>
    public static IReadOnlyList<WindowSizeDefinition> All { get; } = new WindowSizeDefinition[]
    {
        new(WindowSize.Small, "小", 360, 640),
        new(WindowSize.Medium, "中", 540, 960),
        new(WindowSize.Large, "大", 720, 1280),
        new(WindowSize.ExtraLarge, "特大", 1080, 1920),
        new(WindowSize.Fullscreen, "全画面", 0, 0),
    };

    public static WindowSizeDefinition Get(WindowSize size) => All[(int)size];
}
