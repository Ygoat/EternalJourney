namespace EternalJourney.Cores.Models.Enemy;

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
    };

    /// <summary>
    /// 1個あたりの量（スクラップは個数、エナジーコアは溜まる SP の %。研究の強化を掛ける前）
    /// </summary>
    public static float AmountOf(PickupKind kind, PickupSize size) => (kind, size) switch
    {
        (PickupKind.Scrap, PickupSize.Small) => 1f,
        (PickupKind.Scrap, PickupSize.Medium) => 3f,
        (PickupKind.Scrap, _) => 8f,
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
    /// 落とすものを、散らばる1個ずつに並べる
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
