namespace EternalJourney.LaunchMovie;

using System.Collections.Generic;
using EternalJourney.Cores.Models.Launch;
using Godot;

/// <summary>
/// カメラの1カット
/// </summary>
/// <param name="Start">始まる時刻（秒）</param>
/// <param name="Position">カメラの位置</param>
/// <param name="Target">見る先</param>
/// <param name="Follow">位置を船からの相対にするか（見る先は、いつも船からの相対なら LookAtShip）</param>
/// <param name="LookAtShip">見る先を船からの相対にするか</param>
/// <param name="Fov">画角（度）</param>
/// <param name="Focus">ピントの距離</param>
/// <param name="TopView">船を真上から見る「上昇」のカットか</param>
/// <param name="Clouds">船の通り道の雲を出すか</param>
public sealed record LaunchShot(
    float Start, LaunchTrack Position, LaunchTrack Target, bool Follow = false, bool LookAtShip = true, float Fov = 50f, float Focus = 14f,
    bool TopView = false, bool Clouds = false);

/// <summary>
/// ムービー1本分の動き。出撃の最後のカットはどれも、船を真上から見る「上昇」で、飛び去った船がバトルの画面の下から入ってくる
/// </summary>
/// <param name="Ship">船の位置</param>
/// <param name="Turn">船の向き（x = 機首上げ、y = 方位、z = 傾き。度）</param>
/// <param name="Thrust">噴射の強さ（x = 後ろ、y = 下）</param>
/// <param name="Shots">カット（始まる順）</param>
/// <param name="IgnitionTime">点火する時刻（秒。不時着では、地面に落ちる時刻）</param>
public sealed record LaunchPlan(
    LaunchTrack Ship, LaunchTrack Turn, LaunchTrack Thrust, IReadOnlyList<LaunchShot> Shots, float IgnitionTime)
{
    /// <summary>
    /// 出撃のムービーの長さ（秒）
    /// </summary>
    public const float LAUNCH_DURATION = 6.9f;

    /// <summary>
    /// 不時着のムービーの長さ（秒）
    /// </summary>
    public const float CRASH_DURATION = 7.4f;

    /// <summary>
    /// 船が止まる時刻（秒。不時着）
    /// </summary>
    public const float CRASH_REST = 5.4f;

    /// <summary>
    /// このムービーの長さ（秒）
    /// </summary>
    public float Duration { get; init; } = LAUNCH_DURATION;

    /// <summary>
    /// 不時着のムービーか
    /// </summary>
    public bool IsCrash { get; init; }

    /// <summary>
    /// カメラが大きく揺れる時刻（秒。点火のほかに揺らすとき）
    /// </summary>
    public IReadOnlyList<float> Jolts { get; init; } = System.Array.Empty<float>();

    /// <summary>
    /// 場所の名前と黒帯を引っ込め始める時刻（秒）
    /// </summary>
    public float CaptionEnd => IsCrash ? Duration + 1f : ASCENT_START;

    /// <summary>
    /// 最後のカット（上昇）が始まる時刻（秒）
    /// </summary>
    public const float ASCENT_START = 4.5f;

    /// <summary>
    /// 船がカメラを置いて、画面の上へ飛び去り始める時刻（秒）
    /// </summary>
    public const float LEAVE_START = 6.25f;

    /// <summary>
    /// 飛び去るときに進む距離（最後の眺めで、噴射まで画面の外に出る長さ）
    /// </summary>
    public const float LEAVE_DISTANCE = 21f;

    /// <summary>
    /// その時刻に、船がカメラよりどれだけ前へ進んでいるか
    /// </summary>
    public static float LeadAt(float time)
    {
        float t = Mathf.Clamp((time - LEAVE_START) / (LAUNCH_DURATION - LEAVE_START), 0f, 1f);
        return LEAVE_DISTANCE * t * t;
    }

    /// <summary>
    /// その時刻に、船がカメラを置いて前へ進んでいる距離（不時着では置いていかない）
    /// </summary>
    public float LeadOf(float time) => IsCrash ? 0f : LeadAt(time);

    /// <summary>
    /// その時刻のエンジン音の強さ（0〜1）。点火の前は低くうなり、噴射に合わせて強まり、飛び去ると遠のく
    /// </summary>
    public float EngineAt(float time)
    {
        Vector3 thrust = Thrust.At(time);
        float power = Mathf.Lerp(0.2f, 1f, Mathf.Clamp(Mathf.Max(thrust.X, thrust.Y) / 1.6f, 0f, 1f));
        if (IsCrash)
        {
            // 落ちた衝撃でエンジンが止まる
            return power * Mathf.Clamp((CRASH_REST - time) / (CRASH_REST - IgnitionTime), 0f, 1f);
        }
        return power * Mathf.Lerp(1f, 0.35f, LeadAt(time) / LEAVE_DISTANCE);
    }

    /// <summary>
    /// その時刻のカットの番号
    /// </summary>
    public int ShotIndexAt(float time)
    {
        int index = 0;
        for (int i = 1; i < Shots.Count; i++)
        {
            if (time >= Shots[i].Start)
            {
                index = i;
            }
        }
        return index;
    }

    /// <summary>
    /// 上昇のカット。後ろ上から回り込み、最後はバトルと同じ真上からの眺めで、船が画面の上へ飛び去る（位置は船の方位に合わせて回す）
    /// </summary>
    private static readonly LaunchShot Ascent = new(ASCENT_START,
        new LaunchTrack((ASCENT_START, new(0f, 9f, 11f)), (5.5f, new(0f, 16f, 7f)), (6.5f, new(0f, 22.4f, 0.02f)), (LAUNCH_DURATION, new(0f, 22.4f, 0.02f))),
        LaunchTrack.Fixed(0f, 0f, 0.1f), Follow: true, Focus: 20f, TopView: true, Clouds: true);

    /// <summary>
    /// 不時着して止まったときの、船の高さと向き（海では沈みかけて浮く）
    /// </summary>
    private static (Vector3 Position, Vector3 Turn) RestOf(CrashSite site) => site == CrashSite.Ocean
        ? (new Vector3(0f, -0.25f, 0f), new Vector3(-9f, 12f, 11f))
        : (new Vector3(0f, 0.35f, 0f), new Vector3(-8f, 14f, 9f));

    /// <summary>
    /// 不時着: 宇宙から煙を引いて落ち、地面を削りながら滑って止まる
    /// </summary>
    private static LaunchPlan CrashOf(CrashSite site)
    {
        (Vector3 rest, Vector3 lean) = RestOf(site);
        return new LaunchPlan(
            new LaunchTrack((0f, V(-8f, 122f, 172f)), (1.2f, V(-5f, 84f, 128f)), (2.3f, V(-2f, 44f, 86f)), (3.1f, V(0f, 14f, 48f)), (3.65f, V(0f, 0.9f, 22f)),
                (3.95f, V(0f, 2.8f, 14f)), (4.3f, V(0f, 0.6f, 7f)), (CRASH_REST, rest)),
            new LaunchTrack((0f, V(-34f, -4f, -22f)), (0.8f, V(-30f, 4f, 24f)), (1.6f, V(-34f, -5f, -20f)), (2.3f, V(-28f, 3f, 14f)), (3.1f, V(-14f, 0f, -8f)), (3.65f, V(3f, 0f, -5f)),
                (3.95f, V(10f, 5f, 9f)), (4.3f, V(-6f, 9f, -8f)), (CRASH_REST, lean)),
            new LaunchTrack((0f, V(1.3f, 0f, 0f)), (0.5f, V(0.2f, 0f, 0f)), (0.9f, V(1.2f, 0f, 0f)), (1.4f, V(0.1f, 0f, 0f)), (1.9f, V(0.9f, 0f, 0f)), (2.5f, V(0f, 0f, 0f)),
                (2.9f, V(0.5f, 1.3f, 0f)), (3.6f, V(0.3f, 1.2f, 0f)), (3.7f, V(0f, 0f, 0f))),
            new LaunchShot[]
            {
                new(0f, new LaunchTrack((0f, V(5f, 5.5f, 11f)), (2.3f, V(-3.5f, 6.5f, 10f))), LaunchTrack.Fixed(0f, -0.5f, -2f), Follow: true, Fov: 56f, Focus: 13f, Clouds: true),
                new(2.3f, new LaunchTrack((2.3f, V(7.5f, 1.6f, -7f)), (4.9f, V(8.2f, 1.9f, -8.4f))), new LaunchTrack((2.3f, V(0f, 0f, 0f)), (4.9f, V(0f, 0.6f, 0f))), Fov: 58f, Focus: 12f),
                new(4.9f, new LaunchTrack((4.9f, V(-8f, 3.2f, -8f)), (CRASH_DURATION, V(-10f, 7f, -10.5f))), LaunchTrack.Fixed(0f, 0.8f, 0f), Fov: 54f, Focus: 13f),
            }, 3.65f)
        {
            IsCrash = true, Duration = CRASH_DURATION, Jolts = new[] { 4.3f },
        };
    }

    /// <summary>
    /// 不時着した場所からの出撃: クルーが直した船が、一度エンジンを空振りさせてから、体を揺すって抜け出す
    /// </summary>
    private static LaunchPlan RelaunchOf(CrashSite site)
    {
        (Vector3 rest, Vector3 lean) = RestOf(site);
        return new LaunchPlan(
            new LaunchTrack((0f, rest), (1.75f, rest), (2.4f, V(0f, 1.9f, 0f)), (3.3f, V(0f, 7f, -10f)), (4.5f, V(0f, 19f, -34f)), (6.8f, V(0f, 128f, -62f))),
            new LaunchTrack((0f, lean), (1.6f, lean), (1.95f, V(-2f, 11f, -7f)), (2.25f, V(3f, 7f, 6f)), (2.6f, V(5f, 3f, -2f)), (3.3f, V(16f, 0f, -11f)), (4.5f, V(32f, 0f, 0f)), (6.3f, V(0f, 0f, 0f))),
            new LaunchTrack((0.75f, V(0f, 0f, 0f)), (0.85f, V(0.9f, 0.7f, 0f)), (1f, V(0f, 0f, 0f)), (1.15f, V(0.7f, 0.5f, 0f)), (1.25f, V(0f, 0f, 0f)), (1.55f, V(0f, 0f, 0f)),
                (1.75f, V(0.8f, 1.5f, 0f)), (2.5f, V(1f, 1.4f, 0f)), (3.2f, V(1.8f, 0.3f, 0f)), (5f, V(1.9f, 0f, 0f))),
            new LaunchShot[]
            {
                new(0f, new LaunchTrack((0f, V(-7f, 1.7f, 8.4f)), (2.35f, V(-7.8f, 1.9f, 7.4f))), LaunchTrack.Fixed(0.4f, 0.8f, 0f), LookAtShip: false, Fov: 58f, Focus: 10f),
                new(2.35f, new LaunchTrack((2.35f, V(5f, 3.4f, 11f)), (4.5f, V(2.4f, 9f, 2f))), LaunchTrack.Fixed(0f, 0f, -2f), Fov: 54f, Focus: 22f),
                Ascent,
            }, 1.65f)
        {
            Jolts = new[] { 0.8f },
        };
    }

    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <summary>
    /// 種類ごとの動き
    /// </summary>
    public static LaunchPlan Of(LaunchScene scene) => scene switch
    {
        _ when CrashCatalog.IsCrash(scene) => CrashOf(CrashCatalog.SiteOf(scene)!.Value),
        _ when CrashCatalog.IsRelaunch(scene) => RelaunchOf(CrashCatalog.SiteOf(scene)!.Value),
        // 台地の上で点火し、夕陽へ向かって谷を渡る
        LaunchScene.PlateauSunset => new(
            new LaunchTrack((0f, V(0f, 1f, 0f)), (0.9f, V(0f, 1f, 0f)), (2.2f, V(0f, 4.5f, -1f)), (3.2f, V(1f, 8f, -14f)), (4.5f, V(0f, 17f, -40f)), (6.8f, V(0f, 125f, -70f))),
            new LaunchTrack((1.2f, V(0f, 0f, 0f)), (2.2f, V(4f, 0f, 0f)), (3.2f, V(14f, 0f, -12f)), (4.5f, V(30f, 0f, 0f)), (6.3f, V(0f, 0f, 0f))),
            new LaunchTrack((0.5f, V(0f, 0f, 0f)), (0.9f, V(0.35f, 1f, 0f)), (2.2f, V(0.8f, 1.2f, 0f)), (3f, V(1.5f, 0.3f, 0f)), (5f, V(1.8f, 0f, 0f))),
            new LaunchShot[]
            {
                new(0f, new LaunchTrack((0f, V(6f, 1.3f, 10f)), (2.2f, V(7.4f, 1.7f, 8.8f))), new LaunchTrack((0f, V(-0.6f, 0.9f, 0f)), (2.2f, V(-0.4f, 0.2f, 0f))), Fov: 58f, Focus: 9f),
                new(2.2f, new LaunchTrack((2.2f, V(-3.5f, 5.5f, 9f)), (4.5f, V(-2.4f, 9f, 3f))), LaunchTrack.Fixed(0f, 0f, -2f), Fov: 52f, Focus: 26f),
                Ascent,
            }, 0.6f),
        // 誘導灯の間を加速し、崖の先で月へ向かって跳ぶ
        LaunchScene.PlateauNight => new(
            new LaunchTrack((0f, V(0f, 1.1f, 13f)), (0.8f, V(0f, 1.3f, 12f)), (2f, V(0f, 1.7f, -14f)), (3.1f, V(0f, 5f, -44f)), (4.5f, V(0f, 19f, -72f)), (6.8f, V(0f, 130f, -96f))),
            new LaunchTrack((1.6f, V(0f, 0f, 0f)), (2.6f, V(12f, 0f, 0f)), (3.4f, V(24f, 0f, 16f)), (4.5f, V(32f, 0f, 0f)), (6.3f, V(0f, 0f, 0f))),
            new LaunchTrack((0.2f, V(0f, 0.3f, 0f)), (0.7f, V(1.4f, 0.4f, 0f)), (2f, V(1.9f, 0.3f, 0f)), (6f, V(1.9f, 0f, 0f))),
            new LaunchShot[]
            {
                new(0f, new LaunchTrack((0f, V(3.5f, 1.1f, -5.5f)), (2f, V(3.7f, 1.3f, -7f))), new LaunchTrack((0f, V(-0.3f, 0.6f, 0f)), (2f, V(0f, 0f, 0f))), Fov: 60f, Focus: 13f),
                new(1.95f, new LaunchTrack((1.95f, V(3f, 4.6f, 3f)), (4.5f, V(1.4f, 9f, -26f))), LaunchTrack.Fixed(0f, 0.8f, -3f), Fov: 54f, Focus: 24f),
                Ascent,
            }, 0.35f),
        // 広場から、崩れた塔の間を真上へ
        LaunchScene.WastelandRuins => new(
            new LaunchTrack((0f, V(0f, 1f, 0f)), (0.9f, V(0f, 1f, 0f)), (2.2f, V(0f, 6f, -1f)), (4.5f, V(0f, 31f, -12f)), (6.8f, V(0f, 135f, -40f))),
            new LaunchTrack((1f, V(0f, 0f, 0f)), (2.2f, V(8f, 8f, 0f)), (3.4f, V(26f, -6f, 8f)), (4.5f, V(34f, 0f, 0f)), (6.3f, V(0f, 0f, 0f))),
            new LaunchTrack((0.5f, V(0f, 0f, 0f)), (0.9f, V(0.3f, 1.1f, 0f)), (2.2f, V(0.8f, 1.3f, 0f)), (3f, V(1.6f, 0.6f, 0f)), (5f, V(1.8f, 0f, 0f))),
            new LaunchShot[]
            {
                new(0f, new LaunchTrack((0f, V(-4.8f, 1f, 11f)), (2.2f, V(-6f, 1.4f, 9.6f))), new LaunchTrack((0f, V(0.5f, 1.6f, 0f)), (2.2f, V(0.4f, 0.4f, 0f))), Fov: 62f, Focus: 10f),
                new(2.2f, new LaunchTrack((2.2f, V(9f, 19f, 13f)), (4.5f, V(5f, 27f, 12f))), LaunchTrack.Fixed(0f, 0f, -1f), Fov: 54f, Focus: 18f),
                Ascent,
            }, 0.6f),
        // 遠くから低空で迫り、頭上を抜けて火山へ
        LaunchScene.WastelandLava => new(
            new LaunchTrack((0f, V(-3f, 2.4f, -48f)), (1.2f, V(0f, 2f, -20f)), (2.1f, V(0.4f, 3.4f, 7f)), (3.2f, V(3f, 8f, 32f)), (4.5f, V(0f, 21f, 52f)), (6.8f, V(0f, 132f, 80f))),
            new LaunchTrack((0f, V(0f, 180f, -18f)), (1.2f, V(2f, 180f, 10f)), (2.1f, V(8f, 180f, 0f)), (3.2f, V(18f, 180f, -20f)), (4.5f, V(32f, 180f, 0f)), (6.3f, V(0f, 180f, 0f))),
            new LaunchTrack((0f, V(1.3f, 0.2f, 0f)), (2f, V(1.8f, 0.2f, 0f)), (6f, V(1.9f, 0f, 0f))),
            new LaunchShot[]
            {
                new(0f, new LaunchTrack((0f, V(2.6f, 1.5f, 7f)), (2.05f, V(2.2f, 1.1f, 8.5f))), new LaunchTrack((0f, V(0f, 0.6f, 4f)), (1.4f, V(0f, 0f, 0f))), Fov: 56f, Focus: 16f),
                new(2.05f, new LaunchTrack((2.05f, V(-2f, 4.6f, -8f)), (4.5f, V(-1.5f, 11f, 26f))), LaunchTrack.Fixed(0f, 0.5f, 2f), Fov: 54f, Focus: 24f),
                Ascent,
            }, 0f),
        // 海面が泡立ち、水柱とともに飛び出す
        LaunchScene.OceanBurst => new(
            new LaunchTrack((0f, V(0f, -9f, 5f)), (0.9f, V(0f, -6f, 4f)), (1.7f, V(0f, 5f, 0f)), (2.5f, V(0f, 8.5f, -4f)), (3.4f, V(0f, 11f, -16f)), (4.5f, V(0f, 22f, -36f)), (6.8f, V(0f, 130f, -64f))),
            new LaunchTrack((0.9f, V(52f, 0f, 0f)), (1.7f, V(44f, 0f, 14f)), (2.5f, V(6f, 0f, -8f)), (3.4f, V(16f, 0f, 14f)), (4.5f, V(32f, 0f, 0f)), (6.3f, V(0f, 0f, 0f))),
            new LaunchTrack((0f, V(1f, 0.6f, 0f)), (1.6f, V(1.8f, 1.2f, 0f)), (2.6f, V(0.9f, 1f, 0f)), (3.2f, V(1.8f, 0.2f, 0f)), (6f, V(1.9f, 0f, 0f))),
            new LaunchShot[]
            {
                new(0f, new LaunchTrack((0f, V(6.5f, 3f, 17f)), (2.5f, V(7.5f, 2.2f, 15f))), new LaunchTrack((0f, V(0f, 1.4f, 0f)), (0.9f, V(0f, 1.6f, 0f)), (1.7f, V(0f, 4.4f, 0f)), (2.5f, V(0f, 7.6f, -3f))), LookAtShip: false, Fov: 54f, Focus: 17f),
                new(2.5f, new LaunchTrack((2.5f, V(-6f, 5.4f, 6f)), (4.5f, V(-4f, 11f, -6f))), LaunchTrack.Fixed(0f, 0f, -2f), Fov: 54f, Focus: 20f),
                Ascent,
            }, 0.5f),
        // 海面すれすれを航跡を引いて飛び、入道雲へ
        LaunchScene.OceanSkim => new(
            new LaunchTrack((0f, V(0f, 1.7f, 0f)), (2.2f, V(0f, 1.5f, -52f)), (3.3f, V(0f, 4f, -80f)), (4.5f, V(0f, 19f, -108f)), (6.8f, V(0f, 130f, -140f))),
            new LaunchTrack((0f, V(1f, 0f, 9f)), (1.1f, V(2f, 0f, -9f)), (2.2f, V(3f, 0f, 0f)), (3.3f, V(20f, 0f, 14f)), (4.5f, V(34f, 0f, 0f)), (6.3f, V(0f, 0f, 0f))),
            new LaunchTrack((0f, V(1.3f, 0.3f, 0f)), (2.2f, V(1.5f, 0.3f, 0f)), (3f, V(1.9f, 0.1f, 0f))),
            new LaunchShot[]
            {
                new(0f, new LaunchTrack((0f, V(-8.5f, 0.9f, -13f)), (2.2f, V(-11.5f, 2.4f, 1f))), new LaunchTrack((0f, V(0f, 0.8f, 0f)), (2.2f, V(0f, 0.6f, -1f))), Follow: true, Fov: 58f, Focus: 10f),
                new(2.2f, new LaunchTrack((2.2f, V(1.5f, 5f, 13f)), (4.5f, V(0f, 1.5f, 13.5f))), new LaunchTrack((2.2f, V(0f, 1f, -6f)), (4.5f, V(0f, 1f, -2f))), Follow: true, Fov: 56f, Focus: 15f),
                Ascent,
            }, 0f),
        // 樹海の空き地から木の葉を巻き上げて昇り、梢の上を渡る
        LaunchScene.ForestCanopy => new(
            new LaunchTrack((0f, V(0f, 1f, 0f)), (0.8f, V(0f, 1f, 0f)), (2.2f, V(0f, 9.5f, 0f)), (3.3f, V(2f, 13f, -16f)), (4.5f, V(0f, 24f, -36f)), (6.8f, V(0f, 130f, -64f))),
            new LaunchTrack((1f, V(0f, 24f, 0f)), (2.2f, V(4f, 6f, 0f)), (3.3f, V(16f, 0f, -14f)), (4.5f, V(32f, 0f, 0f)), (6.3f, V(0f, 0f, 0f))),
            new LaunchTrack((0.4f, V(0f, 0f, 0f)), (0.8f, V(0.3f, 1.1f, 0f)), (2.2f, V(0.7f, 1.3f, 0f)), (3f, V(1.7f, 0.3f, 0f)), (5f, V(1.9f, 0f, 0f))),
            new LaunchShot[]
            {
                new(0f, new LaunchTrack((0f, V(-7f, 17f, 13f)), (2.2f, V(-9f, 14f, 13f))), new LaunchTrack((0f, V(0f, 0f, 0f)), (2.2f, V(0f, 0f, 0f))), Fov: 54f, Focus: 19f),
                new(2.2f, new LaunchTrack((2.2f, V(4f, 9.5f, 12f)), (4.5f, V(2f, 16f, -8f))), LaunchTrack.Fixed(0f, 0f, -2f), Fov: 54f, Focus: 20f),
                Ascent,
            }, 0.5f),
        // 霧の川を木々の間から抜け出し、光の差す空へ
        _ => new(
            new LaunchTrack((0f, V(0f, 2.2f, -44f)), (1.3f, V(0.6f, 2.4f, -20f)), (2.2f, V(0f, 4f, 6f)), (3.3f, V(0f, 11f, 26f)), (4.5f, V(0f, 25f, 42f)), (6.8f, V(0f, 132f, 70f))),
            new LaunchTrack((0f, V(0f, 180f, 8f)), (1.3f, V(3f, 180f, -10f)), (2.2f, V(10f, 180f, 0f)), (3.3f, V(26f, 180f, 10f)), (4.5f, V(34f, 180f, 0f)), (6.3f, V(0f, 180f, 0f))),
            new LaunchTrack((0f, V(0.9f, 0.4f, 0f)), (2.2f, V(1.5f, 0.3f, 0f)), (3.2f, V(1.9f, 0f, 0f))),
            new LaunchShot[]
            {
                new(0f, new LaunchTrack((0f, V(-1.8f, 1.3f, 5f)), (2.15f, V(-1.4f, 1.1f, 7.6f))), new LaunchTrack((0f, V(0f, 1f, 0f)), (2.15f, V(0f, 0f, 0f))), Fov: 58f, Focus: 16f),
                new(2.15f, new LaunchTrack((2.15f, V(1.2f, 2.4f, -7f)), (4.5f, V(0.6f, 10f, 14f))), LaunchTrack.Fixed(0f, 0.5f, 1f), Fov: 56f, Focus: 22f),
                Ascent,
            }, 0f),
    };
}
