namespace EternalJourney.Cores.Models.Launch;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Stages;

/// <summary>
/// 撃墜された船が不時着する場所（セーブに名前で残すので、名前を変えないこと）
/// </summary>
public enum CrashSite
{
    /// <summary>荒野</summary>
    Desert,

    /// <summary>滅びた街</summary>
    Ruins,

    /// <summary>溶岩の大地</summary>
    Lava,

    /// <summary>海</summary>
    Ocean,

    /// <summary>樹海</summary>
    Forest,
}

/// <summary>
/// 不時着のマスタ（ステージの近くにある惑星と、流すムービー）
/// </summary>
public static class CrashCatalog
{
    /// <summary>
    /// ステージの近くの惑星で、不時着する場所の候補
    /// </summary>
    public static IReadOnlyList<CrashSite> SitesNear(StageId stage) => stage switch
    {
        StageId.Asteroid => new[] { CrashSite.Forest, CrashSite.Ocean, CrashSite.Desert },
        StageId.Nebula => new[] { CrashSite.Ocean, CrashSite.Desert },
        StageId.Graveyard => new[] { CrashSite.Ruins, CrashSite.Desert },
        StageId.Fortress => new[] { CrashSite.Lava, CrashSite.Ruins },
        _ => new[] { CrashSite.Desert },
    };

    /// <summary>
    /// 不時着する場所をランダムに選ぶ（できるだけ直前と違う場所にする）
    /// </summary>
    public static CrashSite Pick(Random random, StageId stage, CrashSite? previous)
    {
        CrashSite[] candidates = SitesNear(stage).Where(site => site != previous).ToArray();
        return candidates[random.Next(candidates.Length)];
    }

    /// <summary>
    /// 不時着するムービー
    /// </summary>
    public static LaunchScene CrashSceneOf(CrashSite site) => site switch
    {
        CrashSite.Desert => LaunchScene.CrashDesert,
        CrashSite.Ruins => LaunchScene.CrashRuins,
        CrashSite.Lava => LaunchScene.CrashLava,
        CrashSite.Ocean => LaunchScene.CrashOcean,
        _ => LaunchScene.CrashForest,
    };

    /// <summary>
    /// 不時着した場所から、もう一度飛び立つムービー
    /// </summary>
    public static LaunchScene RelaunchSceneOf(CrashSite site) => site switch
    {
        CrashSite.Desert => LaunchScene.RelaunchDesert,
        CrashSite.Ruins => LaunchScene.RelaunchRuins,
        CrashSite.Lava => LaunchScene.RelaunchLava,
        CrashSite.Ocean => LaunchScene.RelaunchOcean,
        _ => LaunchScene.RelaunchForest,
    };

    /// <summary>
    /// 不時着のムービーか
    /// </summary>
    public static bool IsCrash(LaunchScene scene) => scene is >= LaunchScene.CrashDesert and <= LaunchScene.CrashForest;

    /// <summary>
    /// 不時着した場所から飛び立つムービーか
    /// </summary>
    public static bool IsRelaunch(LaunchScene scene) => scene is >= LaunchScene.RelaunchDesert and <= LaunchScene.RelaunchForest;

    /// <summary>
    /// ムービーの舞台になる不時着の場所（ふだんの出撃なら null）
    /// </summary>
    public static CrashSite? SiteOf(LaunchScene scene) => IsCrash(scene)
        ? (CrashSite)(scene - LaunchScene.CrashDesert)
        : IsRelaunch(scene) ? (CrashSite)(scene - LaunchScene.RelaunchDesert) : null;
}
