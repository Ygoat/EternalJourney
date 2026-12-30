namespace EternalJourney.LaunchMovie;

using EternalJourney.Cores.Models.Launch;
using Godot;

/// <summary>
/// 土地の種類
/// </summary>
public enum LaunchLand
{
    /// <summary>台地</summary>
    Plateau,

    /// <summary>廃墟</summary>
    Ruins,

    /// <summary>溶岩</summary>
    Lava,

    /// <summary>海</summary>
    Ocean,

    /// <summary>森</summary>
    Forest,

    /// <summary>川の流れる森</summary>
    River,
}

/// <summary>
/// 色の表（assets/launch/ramps.png）の行番号。並びは tools/art/launch.py と合わせる
/// </summary>
public static class LaunchRow
{
    public const float HULL = 0;
    public const float TEAL = 3;
    public const float STEEL = 4;
    public const float GLOW_CYAN = 12;
    public const float GLOW_RED = 13;
    public const float GLOW_ORANGE = 14;
    public const float SAND = 17;
    public const float STRATA = 18;
    public const float DUST = 19;
    public const float ASH = 20;
    public const float CONCRETE = 21;
    public const float RUST = 22;
    public const float BASALT = 23;
    public const float GRASS = 25;
    public const float LEAF = 26;
    public const float PINE = 27;
    public const float TRUNK = 28;
    public const float SEA = 29;
    public const float CLOUD = 30;
    public const float SMOKE = 31;
}

/// <summary>
/// ムービー1本分の景色（土地・空・光・霧の色）
/// </summary>
public sealed record LaunchLook
{
    public required LaunchLand Land { get; init; }

    /// <summary>画面の下に出す場所の名前</summary>
    public required string Title { get; init; }

    public required string Zenith { get; init; }

    public required string Middle { get; init; }

    public required string Horizon { get; init; }

    /// <summary>太陽・月のある方向</summary>
    public required Vector3 Sun { get; init; }

    public string SunColor { get; init; } = "fff4d8";

    public float SunSize { get; init; } = 0.05f;

    /// <summary>クレーターのある月にするか</summary>
    public bool Moon { get; init; }

    /// <summary>地面や船に掛ける色</summary>
    public string Tint { get; init; } = "ffffff";

    /// <summary>影の側の明るさ</summary>
    public float Ambient { get; init; } = 0.24f;

    public float Clouds { get; init; } = 0.4f;

    public string CloudLight { get; init; } = "ffffff";

    public string CloudDark { get; init; } = "9cc0ec";

    public float Stars { get; init; }

    public string Fog { get; init; } = "c8d8f0";

    public float FogNear { get; init; } = 26f;

    public float FogFar { get; init; } = 92f;

    /// <summary>地面にたまる霧の濃さ</summary>
    public float Mist { get; init; }

    public float MistHeight { get; init; }

    /// <summary>光の筋の強さ</summary>
    public float Rays { get; init; }

    /// <summary>噴射で巻き上がるものの色の行</summary>
    public float DustRow { get; init; } = LaunchRow.SMOKE;

    /// <summary>漂うもの（灰・木の葉・砂）の色の行。0 未満なら無し</summary>
    public float DriftRow { get; init; } = -1f;

    /// <summary>
    /// 種類ごとの景色
    /// </summary>
    public static LaunchLook Of(LaunchScene scene) => CrashCatalog.SiteOf(scene) is CrashSite site
        ? Of(LikenessOf(site)) with { Title = CrashCatalog.IsCrash(scene) ? $"近くの惑星に不時着 — {NameOf(site)}" : $"{NameOf(site)} — 再出撃" }
        : OfLaunch(scene);

    /// <summary>
    /// 不時着の場所と同じ景色の、ふだんの出撃
    /// </summary>
    private static LaunchScene LikenessOf(CrashSite site) => site switch
    {
        CrashSite.Desert => LaunchScene.PlateauSunset,
        CrashSite.Ruins => LaunchScene.WastelandRuins,
        CrashSite.Lava => LaunchScene.WastelandLava,
        CrashSite.Ocean => LaunchScene.OceanSkim,
        _ => LaunchScene.ForestCanopy,
    };

    private static string NameOf(CrashSite site) => site switch
    {
        CrashSite.Desert => "荒廃した台地",
        CrashSite.Ruins => "滅びた街",
        CrashSite.Lava => "灼熱の大地",
        CrashSite.Ocean => "真っ青な海",
        _ => "樹海",
    };

    private static LaunchLook OfLaunch(LaunchScene scene) => scene switch
    {
        LaunchScene.PlateauSunset => new()
        {
            Land = LaunchLand.Plateau, Title = "荒廃した台地 — 夕陽",
            Zenith = "3a2468", Middle = "d85860", Horizon = "ffc468", Sun = new(-0.12f, 0.13f, -1f), SunColor = "fff2b8", SunSize = 0.10f,
            Tint = "ffd8b8", Ambient = 0.30f, Clouds = 0.52f, CloudLight = "ffb070", CloudDark = "8c3c68",
            Fog = "e88858", Rays = 0.30f, DustRow = LaunchRow.DUST, DriftRow = LaunchRow.SAND,
        },
        LaunchScene.PlateauNight => new()
        {
            Land = LaunchLand.Plateau, Title = "荒廃した台地 — 月夜",
            Zenith = "060a28", Middle = "142458", Horizon = "3c5c98", Sun = new(0.14f, 0.24f, -1f), SunColor = "f0f8ff", SunSize = 0.1f, Moon = true,
            Tint = "7c98e0", Ambient = 0.20f, Clouds = 0.24f, CloudLight = "5470b0", CloudDark = "1c2c64", Stars = 1f,
            Fog = "24386c", DustRow = LaunchRow.DUST,
        },
        LaunchScene.WastelandRuins => new()
        {
            Land = LaunchLand.Ruins, Title = "荒廃した土地 — 滅びた街",
            Zenith = "4c5468", Middle = "908c8c", Horizon = "d8b890", Sun = new(0.55f, 0.55f, -0.75f), SunColor = "ffeccc", SunSize = 0.055f,
            Tint = "f0dcc4", Ambient = 0.26f, Clouds = 0.62f, CloudLight = "d8c8b4", CloudDark = "68646c",
            Fog = "b09c88", FogNear = 16f, FogFar = 74f, Rays = 0.16f, DustRow = LaunchRow.ASH, DriftRow = LaunchRow.ASH,
        },
        LaunchScene.WastelandLava => new()
        {
            Land = LaunchLand.Lava, Title = "荒廃した土地 — 灼熱の大地",
            Zenith = "180c20", Middle = "50182c", Horizon = "e05428", Sun = new(0.5f, 0.6f, 0.6f), SunColor = "ff9850", SunSize = 0.0f,
            Tint = "f0a088", Ambient = 0.34f, Clouds = 0.64f, CloudLight = "a03c2c", CloudDark = "2c1424",
            Fog = "8c2c24", FogNear = 18f, FogFar = 82f, DustRow = LaunchRow.BASALT, DriftRow = LaunchRow.GLOW_ORANGE,
        },
        LaunchScene.OceanBurst => new()
        {
            Land = LaunchLand.Ocean, Title = "真っ青な海 — 浮上",
            Zenith = "0c50d0", Middle = "3c98f8", Horizon = "b8e8ff", Sun = new(0.35f, 0.75f, -0.7f), SunColor = "fffce8",
            Clouds = 0.30f, Fog = "98d4ff", FogNear = 45f, FogFar = 170f, DustRow = LaunchRow.CLOUD,
        },
        LaunchScene.OceanSkim => new()
        {
            Land = LaunchLand.Ocean, Title = "真っ青な海 — 水平線",
            Zenith = "0a48c8", Middle = "2c8cf4", Horizon = "a4e0ff", Sun = new(-0.25f, 0.42f, -1f), SunColor = "fffce8", SunSize = 0.06f,
            Clouds = 0.36f, Fog = "88ccff", FogNear = 45f, FogFar = 170f, DustRow = LaunchRow.CLOUD,
        },
        LaunchScene.ForestCanopy => new()
        {
            Land = LaunchLand.Forest, Title = "鬱蒼とした森林 — 樹海",
            Zenith = "2470c8", Middle = "70b8e8", Horizon = "e0f4d8", Sun = new(-0.6f, 0.75f, 0.35f), SunColor = "fff8d8",
            Tint = "fff8e0", Clouds = 0.32f, CloudDark = "a8ccdc", Fog = "a8d4c4", FogNear = 24f, FogFar = 84f,
            DustRow = LaunchRow.DUST, DriftRow = LaunchRow.LEAF,
        },
        _ => new()
        {
            Land = LaunchLand.River, Title = "鬱蒼とした森林 — 霧の川",
            Zenith = "4888a0", Middle = "90c4b8", Horizon = "f4f4cc", Sun = new(0.12f, 0.45f, 1f), SunColor = "fffce0", SunSize = 0.07f,
            Tint = "d8f0d8", Ambient = 0.26f, Clouds = 0.24f, CloudLight = "fcfce8", CloudDark = "a4ccc0",
            Fog = "bcdcc4", FogNear = 9f, FogFar = 62f, Mist = 0.55f, MistHeight = 4f, Rays = 0.24f, DustRow = LaunchRow.CLOUD, DriftRow = LaunchRow.LEAF,
        },
    };
}
