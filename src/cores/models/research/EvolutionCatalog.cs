namespace EternalJourney.Cores.Models.Research;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 武器の進化（複数を同時に持てる）
/// </summary>
[Flags]
public enum Evolution
{
    None = 0,

    /// <summary>
    /// 全方位射撃: 弾が、何回かに1回は全方位にも飛ぶ
    /// </summary>
    OmniShot = 1 << 0,

    /// <summary>
    /// 分裂爆発: 爆発弾が破裂すると、まわりに小さな爆発が広がる
    /// </summary>
    SplitBlast = 1 << 1,

    /// <summary>
    /// 分岐レーザー: レーザーが、当たった敵から近くの敵へ枝分かれする
    /// </summary>
    BranchBeam = 1 << 2,

    /// <summary>
    /// 全周放射: 放射が全方向に広がる
    /// </summary>
    RingSpray = 1 << 3,

    /// <summary>
    /// 連鎖電撃: 弾が当たると、ときどき近くの敵へ稲妻が走る
    /// </summary>
    ChainLightning = 1 << 4,

    /// <summary>
    /// 腐食の連鎖: 腐食した敵を倒すと、まわりの敵へ腐食が広がる
    /// </summary>
    Plague = 1 << 5,
}

/// <summary>
/// 進化カードの条件
/// </summary>
/// <param name="Type">カードの種類</param>
/// <param name="Effect">得られる進化</param>
/// <param name="Weapons">この進化が効く武器（どれか1つを積んでいること）</param>
/// <param name="Family">集めるカードの系統</param>
public sealed record EvolutionDefinition(
    ResearchCardType Type,
    Evolution Effect,
    IReadOnlyList<WeaponType> Weapons,
    IReadOnlyList<ResearchCardType> Family);

/// <summary>
/// 進化のマスタ。同じ系統のカードを決まった枚数集めると、次の研究に進化カードが必ず1枚出る
/// </summary>
public static class EvolutionCatalog
{
    /// <summary>
    /// 進化に必要な、同じ系統のカードの枚数
    /// </summary>
    public const int REQUIRED_CARDS = 3;

    /// <summary>
    /// 全方位射撃: 何回に1回、全方位へ撃つか
    /// </summary>
    public const int OMNI_SHOT_EVERY = 4;

    /// <summary>
    /// 全方位射撃: 全方位へ撃つ弾の数
    /// </summary>
    public const int OMNI_SHOT_COUNT = 8;

    /// <summary>
    /// 分裂爆発: 小さな爆発の数
    /// </summary>
    public const int SPLIT_COUNT = 4;

    /// <summary>
    /// 分裂爆発: 元の爆発の中心から、小さな爆発までの距離（px）
    /// </summary>
    public const float SPLIT_DISTANCE = 85f;

    /// <summary>
    /// 分裂爆発: 小さな爆発の半径（px）
    /// </summary>
    public const float SPLIT_RADIUS = 60f;

    /// <summary>
    /// 分裂爆発: 元の弾に対する威力の割合
    /// </summary>
    public const float SPLIT_DAMAGE_RATE = 0.5f;

    /// <summary>
    /// 分岐レーザー: 枝の数
    /// </summary>
    public const int BRANCH_COUNT = 2;

    /// <summary>
    /// 分岐レーザー: 枝が届く距離（px）
    /// </summary>
    public const float BRANCH_RANGE = 170f;

    /// <summary>
    /// 分岐レーザー: 元のレーザーに対する威力の割合
    /// </summary>
    public const float BRANCH_DAMAGE_RATE = 0.5f;

    /// <summary>
    /// 全周放射: 射程の倍率（全方向に広がる代わりに短くなる）
    /// </summary>
    public const float RING_REACH_RATE = 0.75f;

    /// <summary>
    /// 連鎖電撃: 弾が当たったときに稲妻が走る確率
    /// </summary>
    public const float CHAIN_CHANCE = 0.2f;

    /// <summary>
    /// 連鎖電撃: 稲妻が飛び移る敵の数
    /// </summary>
    public const int CHAIN_COUNT = 2;

    /// <summary>
    /// 連鎖電撃: 稲妻が届く距離（px）
    /// </summary>
    public const float CHAIN_RANGE = 180f;

    /// <summary>
    /// 連鎖電撃: 弾の威力に対する稲妻の威力の割合
    /// </summary>
    public const float CHAIN_DAMAGE_RATE = 1f;

    /// <summary>
    /// 腐食の連鎖: 腐食が広がる範囲の半径（px）
    /// </summary>
    public const float PLAGUE_RADIUS = 130f;

    /// <summary>
    /// すべての進化を合わせたもの
    /// </summary>
    public const Evolution EVERYTHING = Evolution.OmniShot | Evolution.SplitBlast | Evolution.BranchBeam
        | Evolution.RingSpray | Evolution.ChainLightning | Evolution.Plague;

    private static WeaponType[] WeaponsWhere(Func<WeaponDefinition, bool> match) =>
        WeaponCatalog.All.Where(match).Select(w => w.Type).ToArray();

    /// <summary>
    /// 全進化
    /// </summary>
    public static readonly IReadOnlyList<EvolutionDefinition> All = new[]
    {
        new EvolutionDefinition(ResearchCardType.OmniShot, Evolution.OmniShot,
            WeaponsWhere(w => w.Kind == WeaponKind.Bullet),
            new[] { ResearchCardType.MultiShot, ResearchCardType.PierceUp, ResearchCardType.BulletSizeUp, ResearchCardType.FireRateUp }),
        new EvolutionDefinition(ResearchCardType.SplitBlast, Evolution.SplitBlast,
            WeaponsWhere(w => w.Kind == WeaponKind.Explosion && !w.Has(WeaponEffect.Pulse)),
            new[] { ResearchCardType.MultiShot, ResearchCardType.BulletSizeUp, ResearchCardType.ReloadUp, ResearchCardType.AtkUp, ResearchCardType.BlastRadiusUp }),
        new EvolutionDefinition(ResearchCardType.BranchBeam, Evolution.BranchBeam,
            WeaponsWhere(w => w.Kind == WeaponKind.Laser),
            new[] { ResearchCardType.ReachUp, ResearchCardType.FireRateUp, ResearchCardType.AtkUp }),
        new EvolutionDefinition(ResearchCardType.RingSpray, Evolution.RingSpray,
            WeaponsWhere(w => w.Kind == WeaponKind.Flame),
            new[] { ResearchCardType.ReachUp, ResearchCardType.ReloadUp, ResearchCardType.FireRateUp }),
        new EvolutionDefinition(ResearchCardType.ChainLightning, Evolution.ChainLightning,
            WeaponsWhere(w => w.Kind == WeaponKind.Bullet),
            new[] { ResearchCardType.CritUp, ResearchCardType.AtkUp, ResearchCardType.BossDamageUp, ResearchCardType.LastStand }),
        new EvolutionDefinition(ResearchCardType.Plague, Evolution.Plague,
            WeaponsWhere(w => w.Element == StatusElement.Corrosion),
            new[] { ResearchCardType.PoisonUp, ResearchCardType.StatusDurationUp, ResearchCardType.ChainBlastUp }),
    };

    /// <summary>
    /// 進化カードの条件を取得する（進化カードでなければ null）
    /// </summary>
    public static EvolutionDefinition? Find(ResearchCardType type) => All.FirstOrDefault(d => d.Type == type);

    /// <summary>
    /// 積んでいる武器に効くか
    /// </summary>
    public static bool Fits(EvolutionDefinition evolution, IReadOnlyList<WeaponType> weapons) =>
        weapons.Any(evolution.Weapons.Contains);

    /// <summary>
    /// 系統のカードを集めた枚数
    /// </summary>
    public static int CountOf(EvolutionDefinition evolution, IReadOnlyList<AcquiredCard> acquired) =>
        acquired.Where(c => evolution.Family.Contains(c.Type)).Sum(c => c.Count);

    /// <summary>
    /// 次の研究で出す進化（なければ null。条件を満たしたものが複数なら、集めた枚数の多いもの）
    /// </summary>
    public static EvolutionDefinition? Ready(IReadOnlyList<AcquiredCard> acquired, IReadOnlyList<WeaponType> weapons) =>
        Remaining(acquired, weapons)
            .Where(d => CountOf(d, acquired) >= REQUIRED_CARDS)
            .OrderByDescending(d => CountOf(d, acquired))
            .FirstOrDefault();

    /// <summary>
    /// そのカードを取ると、どの進化に何枚まで近づくか（近づく進化がなければ空）
    /// </summary>
    public static string HintFor(ResearchCardType type, IReadOnlyList<AcquiredCard> acquired, IReadOnlyList<WeaponType> weapons)
    {
        EvolutionDefinition? nearest = Nearest(type, acquired, weapons);
        return nearest == null
            ? ""
            : $"進化 {ResearchCardCatalog.Get(nearest.Type).Name} {CountOf(nearest, acquired) + 1}/{REQUIRED_CARDS}";
    }

    /// <summary>
    /// そのカードを取ると進化に近づくか
    /// </summary>
    public static bool Advances(ResearchCardType type, IReadOnlyList<AcquiredCard> acquired, IReadOnlyList<WeaponType> weapons) =>
        Nearest(type, acquired, weapons) != null;

    /// <summary>
    /// そのカードが系統に入る進化のうち、いちばん完成に近いもの
    /// </summary>
    private static EvolutionDefinition? Nearest(
        ResearchCardType type, IReadOnlyList<AcquiredCard> acquired, IReadOnlyList<WeaponType> weapons) =>
        Remaining(acquired, weapons)
            .Where(d => d.Family.Contains(type) && CountOf(d, acquired) < REQUIRED_CARDS)
            .OrderByDescending(d => CountOf(d, acquired))
            .FirstOrDefault();

    /// <summary>
    /// 積んでいる武器に効き、まだ取っていない進化
    /// </summary>
    private static IEnumerable<EvolutionDefinition> Remaining(IReadOnlyList<AcquiredCard> acquired, IReadOnlyList<WeaponType> weapons) =>
        All.Where(d => Fits(d, weapons) && acquired.All(c => c.Type != d.Type));
}
