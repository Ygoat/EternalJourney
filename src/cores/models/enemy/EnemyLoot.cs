namespace EternalJourney.Cores.Models.Enemy;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 敵が落とすもの
/// </summary>
public enum PickupKind
{
    /// <summary>
    /// スクラップ（研究の素材）
    /// </summary>
    Scrap,

    /// <summary>
    /// エナジーコア（SP ゲージが溜まる）
    /// </summary>
    Energy,

    /// <summary>
    /// リペアコア（船が直る。ときどき落ちる）
    /// </summary>
    Repair,
}

/// <summary>
/// 回収物の大きさ（絵と、1個あたりの量が変わる）
/// </summary>
public enum PickupSize
{
    Small,
    Medium,
    Large,
}

/// <summary>
/// 大きさごとの個数
/// </summary>
public readonly record struct PieceCount(int Small, int Medium = 0, int Large = 0);

/// <summary>
/// 敵1体が落とすもの
/// </summary>
/// <param name="Scrap">スクラップの個数</param>
/// <param name="Energy">エナジーコアの個数</param>
public readonly record struct Loot(PieceCount Scrap, PieceCount Energy);

/// <summary>
/// 落ちる1個分
/// </summary>
/// <param name="Amount">回収したときに増える量</param>
/// <param name="Size">大きさ</param>
public readonly record struct LootPiece(float Amount, PickupSize Size);

/// <summary>
/// 敵ごとの落とすものの表。硬い敵ほど多く、動力を多く積む敵はエナジーコア、部品の多い敵はスクラップに寄せる
/// </summary>
public static class EnemyLoot
{
    /// <summary>
    /// ボスが落とすもの
    /// </summary>
    public static readonly Loot BOSS = new(Scrap: new(0, 1, 3), Energy: new(0, 0, 4));

    /// <summary>
    /// ボスの部位（砲台など）が落とすもの
    /// </summary>
    public static readonly Loot BOSS_PART = new(Scrap: new(0, 2), Energy: new(0, 0, 1));

    private static readonly Dictionary<EnemyKind, Loot> TABLE = new()
    {
        [EnemyKind.Swarm] = new(Scrap: new(1), Energy: new(1)),
        [EnemyKind.Normal] = new(Scrap: new(1), Energy: new(2)),
        [EnemyKind.SineWave] = new(Scrap: new(1), Energy: new(2)),
        [EnemyKind.Kamikaze] = new(Scrap: new(1), Energy: new(0, 1)),
        [EnemyKind.Homing] = new(Scrap: new(2), Energy: new(0, 1)),
        [EnemyKind.StopAndGo] = new(Scrap: new(0, 1), Energy: new(2)),
        [EnemyKind.Orbit] = new(Scrap: new(2), Energy: new(1, 1)),
        [EnemyKind.Column] = new(Scrap: new(0, 1), Energy: new(2)),
        [EnemyKind.Heavy] = new(Scrap: new(1, 2), Energy: new(1, 2)),
        [EnemyKind.Squad] = new(Scrap: new(1), Energy: new(1)),
        [EnemyKind.Splitter] = new(Scrap: new(1), Energy: new(1)),
        [EnemyKind.Fragment] = new(Scrap: new(1), Energy: new(1)),
        [EnemyKind.Leech] = new(Scrap: new(1), Energy: new(0, 1)),
        [EnemyKind.Guardian] = new(Scrap: new(0, 2), Energy: new(0, 1)),
        [EnemyKind.Lancer] = new(Scrap: new(1, 1), Energy: new(0, 2)),
        [EnemyKind.Gatler] = new(Scrap: new(0, 1), Energy: new(0, 1)),
        [EnemyKind.Battery] = new(Scrap: new(0, 2), Energy: new(0, 1)),
        [EnemyKind.Runner] = new(Scrap: new(1), Energy: new(0, 1)),
        [EnemyKind.Spiral] = new(Scrap: new(2), Energy: new(1, 1)),
        [EnemyKind.Bulwark] = new(Scrap: new(1, 2), Energy: new(0, 1)),
        [EnemyKind.Regenerator] = new(Scrap: new(2), Energy: new(0, 2)),
    };

    /// <summary>
    /// 群れの小さな敵がリペアコアを落とす確率（数が多いので低くする）
    /// </summary>
    public const float SWARM_REPAIR = 0.045f;

    /// <summary>
    /// ふつうの敵がリペアコアを落とす確率
    /// </summary>
    public const float REPAIR = 0.108f;

    /// <summary>
    /// 重い敵がリペアコアを落とす確率
    /// </summary>
    public const float HEAVY_REPAIR = 0.27f;

    /// <summary>
    /// リペアコアを落とす確率と大きさ（ボスは必ず大きいものを落とす）
    /// </summary>
    public static (float Chance, PickupSize Size) RepairOf(EnemyKind? species, bool isBoss) => species switch
    {
        _ when isBoss => (1f, PickupSize.Large),
        null => (0.5f, PickupSize.Medium),
        EnemyKind.Swarm or EnemyKind.Squad or EnemyKind.Fragment => (SWARM_REPAIR, PickupSize.Small),
        EnemyKind.Heavy or EnemyKind.Guardian or EnemyKind.Battery or EnemyKind.Bulwark => (HEAVY_REPAIR, PickupSize.Medium),
        _ => (REPAIR, PickupSize.Small),
    };

    /// <summary>
    /// 敵を倒したときに落ちるもの（リペアコアだけは抽選する）
    /// </summary>
    /// <param name="kind">落とす種類</param>
    /// <param name="species">雑魚の種類（ボスとボスの部位は null）</param>
    /// <param name="isBoss">ボスの本体か</param>
    /// <param name="repairBonus">リペアコアが出る確率の上乗せ（研究とスキル）</param>
    /// <param name="roll">抽選（0〜1）</param>
    public static IReadOnlyList<LootPiece> Drops(PickupKind kind, EnemyKind? species, bool isBoss, float repairBonus, Func<double> roll)
    {
        if (kind != PickupKind.Repair)
        {
            return Pieces(kind, For(species, isBoss));
        }
        (float chance, PickupSize size) = RepairOf(species, isBoss);
        return roll() < chance + repairBonus ? new[] { new LootPiece(AmountOf(kind, size), size) } : Array.Empty<LootPiece>();
    }

    /// <summary>
    /// 1個あたりの量（スクラップは個数、エナジーコアは溜まる SP の %、リペアコアは直る HP。研究の強化を掛ける前）
    /// </summary>
    public static float AmountOf(PickupKind kind, PickupSize size) => (kind, size) switch
    {
        (PickupKind.Scrap, PickupSize.Small) => 1f,
        (PickupKind.Scrap, PickupSize.Medium) => 3f,
        (PickupKind.Scrap, _) => 8f,
        (PickupKind.Repair, PickupSize.Small) => 30f,
        (PickupKind.Repair, PickupSize.Medium) => 70f,
        (PickupKind.Repair, _) => 200f,
        (_, PickupSize.Small) => 1f,
        (_, PickupSize.Medium) => 3f,
        _ => 9f,
    };

    /// <summary>
    /// その敵が落とすもの
    /// </summary>
    /// <param name="species">雑魚の種類（ボスとボスの部位は null）</param>
    /// <param name="isBoss">ボスの本体か</param>
    public static Loot For(EnemyKind? species, bool isBoss) =>
        isBoss ? BOSS : species is EnemyKind kind ? TABLE[kind] : BOSS_PART;

    /// <summary>
    /// 必ず落とすもの（スクラップ・エナジーコア）を、散らばる1個ずつに並べる
    /// </summary>
    public static IReadOnlyList<LootPiece> Pieces(PickupKind kind, Loot loot)
    {
        PieceCount count = kind == PickupKind.Scrap ? loot.Scrap : loot.Energy;
        return Enumerable.Repeat(PickupSize.Large, count.Large)
            .Concat(Enumerable.Repeat(PickupSize.Medium, count.Medium))
            .Concat(Enumerable.Repeat(PickupSize.Small, count.Small))
            .Select(size => new LootPiece(AmountOf(kind, size), size))
            .ToArray();
    }

    /// <summary>
    /// 落とす量の合計
    /// </summary>
    public static float Total(PickupKind kind, Loot loot) => Pieces(kind, loot).Sum(piece => piece.Amount);
}
