namespace EternalJourney.Cores.Models.Research;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 武器の進化（複数を同時に持て、それぞれ段階を上げていける）
/// </summary>
public enum Evolution
{
    /// <summary>
    /// 全方位射撃: 弾とレーザーの射線が増えていく
    /// </summary>
    OmniShot,

    /// <summary>
    /// 分裂爆発: 爆発弾が破裂すると、まわりに小さな爆発が広がる
    /// </summary>
    SplitBlast,

    /// <summary>
    /// 分岐レーザー: レーザーが、当たった敵から近くの敵へ枝分かれする
    /// </summary>
    BranchBeam,

    /// <summary>
    /// 全周放射: 放射の角度が広がっていく
    /// </summary>
    RingSpray,

    /// <summary>
    /// 連鎖電撃: 弾が当たると、ときどき近くの敵へ稲妻が走る
    /// </summary>
    ChainLightning,

    /// <summary>
    /// 腐食の連鎖: 腐食した敵を倒すと、まわりの敵へ腐食が広がる
    /// </summary>
    Plague,
}

/// <summary>
/// 進化ごとの段階（0 はまだ進化していない）。不変の値で、上げると新しい値を返す
/// </summary>
public readonly record struct EvolutionStages
{
    /// <summary>
    /// 1つの進化に使うビット数
    /// </summary>
    private const int BITS = 2;

    private readonly int _packed;

    private EvolutionStages(int packed)
    {
        _packed = packed;
    }

    /// <summary>
    /// 進化の段階（0〜MAX_STAGE）
    /// </summary>
    public int Of(Evolution evolution) => (_packed >> ((int)evolution * BITS)) & ((1 << BITS) - 1);

    /// <summary>
    /// 段階を1つ上げる（最高なら変わらない）
    /// </summary>
    public EvolutionStages Up(Evolution evolution) => With(evolution, Of(evolution) + 1);

    /// <summary>
    /// 段階を決める
    /// </summary>
    public EvolutionStages With(Evolution evolution, int stage)
    {
        int shift = (int)evolution * BITS;
        int value = Math.Clamp(stage, 0, EvolutionCatalog.MAX_STAGE);
        return new EvolutionStages((_packed & ~(((1 << BITS) - 1) << shift)) | (value << shift));
    }

    /// <summary>
    /// 進化ごとに、高いほうの段階を取る
    /// </summary>
    public static EvolutionStages Max(EvolutionStages a, EvolutionStages b)
    {
        EvolutionStages result = a;
        foreach (Evolution evolution in Enum.GetValues<Evolution>())
        {
            result = result.With(evolution, Math.Max(a.Of(evolution), b.Of(evolution)));
        }
        return result;
    }
}

/// <summary>
/// 進化の1段階の強さ（意味は進化ごとに違う。EvolutionCatalog の表を見る）
/// </summary>
/// <param name="Amount">増える数・角度・範囲</param>
/// <param name="Rate">増えた分の威力（元の攻撃に対する割合）</param>
/// <param name="Chance">起きる確率</param>
public readonly record struct EvolutionStep(int Amount, float Rate, float Chance = 1f);

/// <summary>
/// 進化カードの条件
/// </summary>
/// <param name="Type">カードの種類</param>
/// <param name="Effect">得られる進化</param>
/// <param name="Weapons">この進化が効く武器（どれか1つを積んでいること）</param>
/// <param name="Family">集めるカードの系統</param>
/// <param name="Steps">段階ごとの強さ</param>
public sealed record EvolutionDefinition(
    ResearchCardType Type,
    Evolution Effect,
    IReadOnlyList<WeaponType> Weapons,
    IReadOnlyList<ResearchCardType> Family,
    IReadOnlyList<EvolutionStep> Steps);

/// <summary>
/// 進化のマスタ。同じ系統のカードを決まった枚数集めるたびに、次の研究で段階を1つ上げるカードが必ず1枚出る
/// </summary>
public static class EvolutionCatalog
{
    /// <summary>
    /// 段階の数
    /// </summary>
    public const int MAX_STAGE = 3;

    /// <summary>
    /// 最初の段階に必要な、同じ系統のカードの枚数
    /// </summary>
    public const int FIRST_CARDS = 2;

    /// <summary>
    /// 次の段階までに、さらに必要な枚数
    /// </summary>
    public const int CARDS_PER_STAGE = 1;

    /// <summary>
    /// 全方位射撃: となりの射線との角度（度）
    /// </summary>
    public const float OMNI_ANGLE = 14f;

    /// <summary>
    /// 分裂爆発: 元の爆発の中心から、小さな爆発までの距離（px）
    /// </summary>
    public const float SPLIT_DISTANCE = 85f;

    /// <summary>
    /// 分裂爆発: 小さな爆発の半径（px）
    /// </summary>
    public const float SPLIT_RADIUS = 60f;

    /// <summary>
    /// 分岐レーザー: 枝が届く距離（px）
    /// </summary>
    public const float BRANCH_RANGE = 170f;

    /// <summary>
    /// 連鎖電撃: 稲妻が届く距離（px）
    /// </summary>
    public const float CHAIN_RANGE = 180f;

    private static WeaponType[] WeaponsWhere(Func<WeaponDefinition, bool> match) =>
        WeaponCatalog.All.Where(match).Select(w => w.Type).ToArray();

    /// <summary>
    /// 全進化
    /// </summary>
    public static readonly IReadOnlyList<EvolutionDefinition> All = new[]
    {
        new EvolutionDefinition(ResearchCardType.OmniShot, Evolution.OmniShot,
            WeaponsWhere(w => w.Kind is WeaponKind.Bullet or WeaponKind.Explosion or WeaponKind.Laser),
            new[] { ResearchCardType.MultiShot, ResearchCardType.PierceUp, ResearchCardType.BulletSizeUp, ResearchCardType.FireRateUp },
            // Amount: 増える射線の数（左右に同じ数）
            new EvolutionStep[] { new(2, 0.25f), new(4, 0.35f), new(6, 0.45f) }),
        new EvolutionDefinition(ResearchCardType.SplitBlast, Evolution.SplitBlast,
            WeaponsWhere(w => w.Kind == WeaponKind.Explosion && !w.Has(WeaponEffect.Pulse)),
            new[] { ResearchCardType.MultiShot, ResearchCardType.BulletSizeUp, ResearchCardType.ReloadUp, ResearchCardType.AtkUp, ResearchCardType.BlastRadiusUp },
            // Amount: 小さな爆発の数
            new EvolutionStep[] { new(2, 0.4f), new(4, 0.5f), new(6, 0.6f) }),
        new EvolutionDefinition(ResearchCardType.BranchBeam, Evolution.BranchBeam,
            WeaponsWhere(w => w.Kind == WeaponKind.Laser),
            new[] { ResearchCardType.ReachUp, ResearchCardType.FireRateUp, ResearchCardType.AtkUp },
            // Amount: 枝の数
            new EvolutionStep[] { new(1, 0.5f), new(2, 0.6f), new(3, 0.7f) }),
        new EvolutionDefinition(ResearchCardType.RingSpray, Evolution.RingSpray,
            WeaponsWhere(w => w.Kind == WeaponKind.Flame),
            new[] { ResearchCardType.ReachUp, ResearchCardType.ReloadUp, ResearchCardType.FireRateUp },
            // Amount: 広がる角度（度）
            new EvolutionStep[] { new(120, 0.4f), new(240, 0.55f), new(360, 0.7f) }),
        new EvolutionDefinition(ResearchCardType.ChainLightning, Evolution.ChainLightning,
            WeaponsWhere(w => w.Kind == WeaponKind.Bullet),
            new[] { ResearchCardType.CritUp, ResearchCardType.AtkUp, ResearchCardType.BossDamageUp, ResearchCardType.LastStand },
            // Amount: 稲妻が飛び移る敵の数
            new EvolutionStep[] { new(1, 0.6f, 0.2f), new(2, 0.8f, 0.25f), new(3, 1f, 0.3f) }),
        new EvolutionDefinition(ResearchCardType.Plague, Evolution.Plague,
            WeaponsWhere(w => w.Element == StatusElement.Corrosion),
            new[] { ResearchCardType.PoisonUp, ResearchCardType.StatusDurationUp, ResearchCardType.ChainBlastUp },
            // Amount: 広がる範囲の半径（px）、Rate: うつる腐食の量（ゲージの満タンに対する割合）
            new EvolutionStep[] { new(100, 0.3f), new(130, 0.6f), new(160, 0.9f) }),
    };

    private static readonly Dictionary<Evolution, EvolutionDefinition> _byEffect = All.ToDictionary(d => d.Effect);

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
    /// 全方位射撃: 増えた射線の、本線からの角度（ラジアン。左右交互に外側へ広がる）
    /// </summary>
    /// <param name="index">増えた射線の番号</param>
    /// <param name="fan">本線がもともと広がっている角度の半分（ラジアン。この外側に足す）</param>
    public static float SideAngle(int index, float fan = 0f)
    {
        float angle = fan + (((index / 2) + 1) * OMNI_ANGLE * MathF.PI / 180f);
        return index % 2 == 0 ? angle : -angle;
    }

    /// <summary>
    /// その段階の強さ（0 段階なら効果なし）
    /// </summary>
    public static EvolutionStep StepOf(Evolution evolution, int stage) =>
        stage <= 0 ? default : _byEffect[evolution].Steps[Math.Min(stage, MAX_STAGE) - 1];

    /// <summary>
    /// その段階に上がるのに必要な、系統のカードの枚数（1段階目からの累計）
    /// </summary>
    public static int RequiredCards(int stage) => FIRST_CARDS + ((stage - 1) * CARDS_PER_STAGE);

    /// <summary>
    /// 今の段階（取った進化カードの枚数）
    /// </summary>
    public static int StageOf(EvolutionDefinition evolution, IReadOnlyList<AcquiredCard> acquired) =>
        Math.Min(MAX_STAGE, acquired.Where(c => c.Type == evolution.Type).Sum(c => c.Count));

    /// <summary>
    /// 次の研究で出す進化（なければ null。条件を満たしたものが複数なら、段階の低いもの、次に集めた枚数の多いもの）
    /// </summary>
    public static EvolutionDefinition? Ready(IReadOnlyList<AcquiredCard> acquired, IReadOnlyList<WeaponType> weapons) =>
        Remaining(acquired, weapons)
            .Where(d => MissingCards(d, acquired) <= 0)
            .OrderBy(d => StageOf(d, acquired))
            .ThenByDescending(d => CountOf(d, acquired))
            .FirstOrDefault();

    /// <summary>
    /// そのカードを取ると、どの進化の次の段階に何枚まで近づくか（近づく進化がなければ空）
    /// </summary>
    public static string HintFor(ResearchCardType type, IReadOnlyList<AcquiredCard> acquired, IReadOnlyList<WeaponType> weapons)
    {
        if (Nearest(type, acquired, weapons) is not EvolutionDefinition nearest)
        {
            return "";
        }
        int stage = StageOf(nearest, acquired) + 1;
        return $"進化 {ResearchCardCatalog.Get(nearest.Type).NameAt(stage)} {CountOf(nearest, acquired) + 1}/{RequiredCards(stage)}";
    }

    /// <summary>
    /// そのカードを取ると進化に近づくか
    /// </summary>
    public static bool Advances(ResearchCardType type, IReadOnlyList<AcquiredCard> acquired, IReadOnlyList<WeaponType> weapons) =>
        Nearest(type, acquired, weapons) != null;

    /// <summary>
    /// そのカードが系統に入る進化のうち、次の段階にいちばん近いもの
    /// </summary>
    private static EvolutionDefinition? Nearest(
        ResearchCardType type, IReadOnlyList<AcquiredCard> acquired, IReadOnlyList<WeaponType> weapons) =>
        Remaining(acquired, weapons)
            .Where(d => d.Family.Contains(type) && MissingCards(d, acquired) > 0)
            .OrderBy(d => MissingCards(d, acquired))
            .FirstOrDefault();

    /// <summary>
    /// 次の段階まで、あと何枚足りないか（0 以下なら足りている）
    /// </summary>
    private static int MissingCards(EvolutionDefinition evolution, IReadOnlyList<AcquiredCard> acquired) =>
        RequiredCards(StageOf(evolution, acquired) + 1) - CountOf(evolution, acquired);

    /// <summary>
    /// 積んでいる武器に効き、まだ段階を上げられる進化
    /// </summary>
    private static IEnumerable<EvolutionDefinition> Remaining(IReadOnlyList<AcquiredCard> acquired, IReadOnlyList<WeaponType> weapons) =>
        All.Where(d => Fits(d, weapons) && StageOf(d, acquired) < MAX_STAGE);
}
