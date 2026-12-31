namespace EternalJourney.Cores.Models.Stages;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Audio;
using EternalJourney.Cores.Models.Enemy;

/// <summary>
/// ステージの種類（開く順。セーブに名前で残すので、名前を変えないこと）
/// </summary>
public enum StageId
{
    /// <summary>
    /// 小惑星帯
    /// </summary>
    Asteroid,

    /// <summary>
    /// 星雲
    /// </summary>
    Nebula,

    /// <summary>
    /// 廃船の墓場
    /// </summary>
    Graveyard,

    /// <summary>
    /// 敵要塞
    /// </summary>
    Fortress,
}

/// <summary>
/// ステージ1つ分の設定
/// </summary>
/// <param name="Id">種類</param>
/// <param name="Name">表示名</param>
/// <param name="Description">説明文</param>
/// <param name="ImagePath">選択画面に出す絵</param>
/// <param name="Featured">よく出る敵（出る割合が増え、早いうちから出る）</param>
/// <param name="FeaturedText">よく出る敵の表示</param>
/// <param name="Bosses">待ち構えるボス（先頭はステージの顔。バトルごとに順番を混ぜて出す）</param>
/// <param name="Track">バトルの曲</param>
/// <param name="HpMultiplier">敵の耐久の倍率</param>
/// <param name="AtkMultiplier">敵の攻撃力の倍率</param>
/// <param name="CoreMultiplier">持ち帰るコアの倍率</param>
public sealed record StageDefinition(
    StageId Id,
    string Name,
    string Description,
    string ImagePath,
    IReadOnlyList<EnemyKind> Featured,
    string FeaturedText,
    IReadOnlyList<BossKind> Bosses,
    BgmTrack Track,
    float HpMultiplier,
    float AtkMultiplier,
    float CoreMultiplier)
{
    /// <summary>
    /// ボスの名前を並べたもの
    /// </summary>
    public string BossNames => string.Join("・", Bosses.Select(boss => EnemyCatalog.Get(boss).Name));
}

/// <summary>
/// ステージのマスタ
/// </summary>
public static class StageCatalog
{
    /// <summary>
    /// すべてのステージ（開く順）
    /// </summary>
    public static readonly IReadOnlyList<StageDefinition> All = new StageDefinition[]
    {
        new(StageId.Asteroid, "小惑星帯", "旅の始まり。どの敵もまんべんなく現れる", ImageOf("asteroid"),
            Array.Empty<EnemyKind>(), "なし",
            new[] { BossKind.Flagship, BossKind.Burner, BossKind.Miner }, BgmTrack.Battle, 1f, 1f, 1f),
        new(StageId.Nebula, "星雲", "ガスの海。すばやい群れが四方から寄ってくる", ImageOf("nebula"),
            new[] { EnemyKind.SineWave, EnemyKind.Orbit, EnemyKind.Swarm, EnemyKind.Splitter, EnemyKind.Spiral }, "蛇行・周回・群れ・分裂・渦巻",
            new[] { BossKind.Barrage, BossKind.Prism, BossKind.Storm }, BgmTrack.Nebula, 1.6f, 1.3f, 1.5f),
        new(StageId.Graveyard, "廃船の墓場", "沈んだ船の間から、体当たりの機体が飛び出してくる", ImageOf("graveyard"),
            new[] { EnemyKind.Kamikaze, EnemyKind.Homing, EnemyKind.Leech, EnemyKind.Regenerator }, "突撃・追尾・吸着・再生",
            new[] { BossKind.Summoner, BossKind.Reaper, BossKind.Plague }, BgmTrack.Graveyard, 2.8f, 1.8f, 2.2f),
        new(StageId.Fortress, "敵要塞", "敵の本拠地。硬い部隊が守りを固める", ImageOf("fortress"),
            new[] { EnemyKind.Heavy, EnemyKind.Column, EnemyKind.Guardian, EnemyKind.Lancer, EnemyKind.Bulwark }, "重装・縦列・盾持ち・光線砲・重殻",
            new[] { BossKind.Citadel, BossKind.Cannon, BossKind.Emperor }, BgmTrack.Fortress, 3.2f, 2f, 3f),
    };

    public static StageDefinition Get(StageId id) => All.First(stage => stage.Id == id);

    /// <summary>
    /// 1つ前のステージ（最初のステージなら null）
    /// </summary>
    public static StageDefinition? Previous(StageId id) => id == All[0].Id ? null : All[(int)id - 1];

    /// <summary>
    /// 次のステージ（最後のステージなら null）
    /// </summary>
    public static StageDefinition? Next(StageId id) => (int)id + 1 < All.Count ? All[(int)id + 1] : null;

    private static string ImageOf(string name) => $"res://assets/pixel/ui/stage_{name}.png";
}
