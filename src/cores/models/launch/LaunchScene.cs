namespace EternalJourney.Cores.Models.Launch;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 出撃ムービーの種類（4つの土地に2種類ずつ）と、不時着・不時着した場所からの出撃（どちらも CrashSite の順に並べる）
/// </summary>
public enum LaunchScene
{
    /// <summary>
    /// 荒廃した台地: 夕陽の中、台地の上から垂直に離陸する
    /// </summary>
    PlateauSunset,

    /// <summary>
    /// 荒廃した台地: 夜の滑走路を走り、崖の先から飛び立つ
    /// </summary>
    PlateauNight,

    /// <summary>
    /// 荒廃した土地: 滅びた街の広場から、塔の間を昇る
    /// </summary>
    WastelandRuins,

    /// <summary>
    /// 荒廃した土地: 溶岩の走る大地を低空で駆け抜ける
    /// </summary>
    WastelandLava,

    /// <summary>
    /// 真っ青な海: 海中から水柱を上げて飛び出す
    /// </summary>
    OceanBurst,

    /// <summary>
    /// 真っ青な海: 海面すれすれを航跡を引いて飛ぶ
    /// </summary>
    OceanSkim,

    /// <summary>
    /// 鬱蒼とした森林: 樹海の空き地から木の葉を巻き上げて昇る
    /// </summary>
    ForestCanopy,

    /// <summary>
    /// 鬱蒼とした森林: 霧の川を抜け、光の差す空へ昇る
    /// </summary>
    ForestMist,

    /// <summary>荒野へ不時着する</summary>
    CrashDesert,

    /// <summary>滅びた街へ不時着する</summary>
    CrashRuins,

    /// <summary>溶岩の大地へ不時着する</summary>
    CrashLava,

    /// <summary>海へ不時着する</summary>
    CrashOcean,

    /// <summary>樹海へ不時着する</summary>
    CrashForest,

    /// <summary>不時着した荒野から、船を直して飛び立つ</summary>
    RelaunchDesert,

    /// <summary>不時着した街から、船を直して飛び立つ</summary>
    RelaunchRuins,

    /// <summary>不時着した溶岩の大地から、船を直して飛び立つ</summary>
    RelaunchLava,

    /// <summary>不時着した海から、船を直して飛び立つ</summary>
    RelaunchOcean,

    /// <summary>不時着した樹海から、船を直して飛び立つ</summary>
    RelaunchForest,
}

/// <summary>
/// 出撃ムービーの選び方
/// </summary>
public static class LaunchScenePicker
{
    /// <summary>
    /// ふだんの出撃に使う全種類
    /// </summary>
    public static readonly IReadOnlyList<LaunchScene> All = Enum.GetValues<LaunchScene>().Where(scene => CrashCatalog.SiteOf(scene) is null).ToArray();

    /// <summary>
    /// ランダムに1つ選ぶ（直前と同じものは選ばない）
    /// </summary>
    public static LaunchScene Pick(Random random, LaunchScene? previous)
    {
        LaunchScene[] candidates = All.Where(scene => scene != previous).ToArray();
        return candidates[random.Next(candidates.Length)];
    }
}
