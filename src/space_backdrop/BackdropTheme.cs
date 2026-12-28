namespace EternalJourney.SpaceBackdrop;

using Godot;

/// <summary>
/// 漂うものの種類
/// </summary>
public enum DebrisKind
{
    /// <summary>
    /// 小惑星
    /// </summary>
    Rock,

    /// <summary>
    /// 壊れた船の破片
    /// </summary>
    Wreck,

    /// <summary>
    /// 要塞の構造物
    /// </summary>
    Structure,
}

/// <summary>
/// ステージ1つ分の背景の見た目
/// </summary>
[GlobalClass]
public partial class BackdropTheme : Resource
{
    [ExportGroup("Nebula")]
    [Export]
    public Color Deep { get; set; } = new(0.012f, 0.014f, 0.045f);

    [Export]
    public Color Mid { get; set; } = new(0.05f, 0.05f, 0.16f);

    [Export]
    public Color High { get; set; } = new(0.12f, 0.08f, 0.27f);

    [Export]
    public Color Hot { get; set; } = new(0.08f, 0.22f, 0.36f);

    /// <summary>
    /// 雲の濃さ
    /// </summary>
    [Export]
    public float Density { get; set; }

    [ExportGroup("Planet")]
    [Export]
    public bool ShowPlanet { get; set; } = true;

    /// <summary>
    /// 自分で光る恒星か
    /// </summary>
    [Export]
    public bool IsStar { get; set; }

    [Export]
    public Vector3 PlanetPosition { get; set; } = new(10.5f, 14.5f, -24f);

    [Export]
    public float PlanetScale { get; set; } = 1f;

    /// <summary>
    /// 表面の色（暗い順に4色）
    /// </summary>
    [Export]
    public Color[] PlanetRamp { get; set; } =
    {
        new(0.03f, 0.05f, 0.16f), new(0.06f, 0.16f, 0.40f), new(0.10f, 0.38f, 0.66f), new(0.32f, 0.70f, 0.84f),
    };

    [Export]
    public Color Land { get; set; } = new(0.30f, 0.52f, 0.42f);

    [Export]
    public Color Cloud { get; set; } = new(0.86f, 0.94f, 1f);

    [Export]
    public Color Rim { get; set; } = new(0.25f, 0.75f, 1f);

    /// <summary>
    /// 沈める強さ（前景を読みやすくする）
    /// </summary>
    [Export]
    public float Haze { get; set; } = 0.45f;

    [Export]
    public Color HazeColor { get; set; } = new(0.152f, 0.188f, 0.333f);

    [ExportGroup("Debris")]
    [Export]
    public DebrisKind Debris { get; set; }

    [Export]
    public int DebrisCount { get; set; } = 48;

    /// <summary>
    /// そのうち手前でぼける大きなものの数
    /// </summary>
    [Export]
    public int NearDebrisCount { get; set; } = 5;

    [Export]
    public float DebrisScale { get; set; } = 1f;

    /// <summary>
    /// 漂うものの色（暗い順に4色）
    /// </summary>
    [Export]
    public Color[] DebrisRamp { get; set; } =
    {
        new(0.045f, 0.045f, 0.11f), new(0.10f, 0.10f, 0.20f), new(0.19f, 0.19f, 0.32f), new(0.36f, 0.36f, 0.50f),
    };

    /// <summary>
    /// 表面の荒さ（岩は大きく、金属の板は小さく）
    /// </summary>
    [Export]
    public float Bumps { get; set; } = 5f;

    /// <summary>
    /// 窓明かりの色（A は付いている窓の割合）
    /// </summary>
    [Export]
    public Color Lamp { get; set; } = new(0f, 0f, 0f, 0f);
}
