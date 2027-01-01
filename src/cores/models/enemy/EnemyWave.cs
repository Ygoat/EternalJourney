namespace EternalJourney.Cores.Models.Enemy;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Stages;

/// <summary>
/// 出現する敵の種類（解放される順）
/// </summary>
public enum EnemyKind
{
    /// <summary>
    /// 直進
    /// </summary>
    Normal,

    /// <summary>
    /// 蛇行
    /// </summary>
    SineWave,

    /// <summary>
    /// 停止と前進を繰り返す
    /// </summary>
    StopAndGo,

    /// <summary>
    /// 追尾
    /// </summary>
    Homing,

    /// <summary>
    /// 周回
    /// </summary>
    Orbit,

    /// <summary>
    /// 軍隊型（小型機の集団）
    /// </summary>
    Swarm,

    /// <summary>
    /// 突撃型（体当たりして自爆）
    /// </summary>
    Kamikaze,

    /// <summary>
    /// 重装型（硬く、撃破時に大爆発）
    /// </summary>
    Heavy,

    /// <summary>
    /// 隊列型（隊で旋回し、横一列に並んでビーム）
    /// </summary>
    Column,

    /// <summary>
    /// 盾持ち型（大きな盾で射撃を引きつける）
    /// </summary>
    Guardian,

    /// <summary>
    /// 編隊型（5機で隊形を変えながら飛ぶ）
    /// </summary>
    Squad,

    /// <summary>
    /// 分裂型（倒すと分裂体に分かれる）
    /// </summary>
    Splitter,

    /// <summary>
    /// 分裂体（分裂型を倒したときだけ出る）
    /// </summary>
    Fragment,

    /// <summary>
    /// 光線砲型（溜めてから強力なレーザーを撃つ）
    /// </summary>
    Lancer,

    /// <summary>
    /// 吸着型（船体に取り付き、HP と SP を奪い続ける）
    /// </summary>
    Leech,

    /// <summary>
    /// 速射型（装甲が厚く、弾をばらまき続ける）
    /// </summary>
    Gatler,

    /// <summary>
    /// 砲列型（4門の砲を並べて一斉に撃つ）
    /// </summary>
    Battery,

    /// <summary>
    /// 疾走型（ジグザグに走り続ける）
    /// </summary>
    Runner,

    /// <summary>
    /// 渦巻型（船のまわりを大きく回りながら近づく）
    /// </summary>
    Spiral,

    /// <summary>
    /// 重殻型（とても耐久が高い）
    /// </summary>
    Bulwark,

    /// <summary>
    /// 再生型（傷が直り続ける）
    /// </summary>
    Regenerator,
}

/// <summary>
/// ボスの種類（図鑑の記録に名前で残すので、名前を変えないこと）
/// </summary>
public enum BossKind
{
    /// <summary>
    /// 旗艦（4門の砲で撃ち続ける）
    /// </summary>
    Flagship,

    /// <summary>
    /// 弾幕型（回りながら輪状に弾をばらまく。撃たない間がある）
    /// </summary>
    Barrage,

    /// <summary>
    /// 召喚型（増援を呼ぶ。呼ぶ間は無防備）
    /// </summary>
    Summoner,

    /// <summary>
    /// 部位破壊型（左右の砲台を壊すまで本体にほとんど効かない）
    /// </summary>
    Citadel,

    /// <summary>
    /// 焼却型（近くに寄って火炎を浴びせる）
    /// </summary>
    Burner,

    /// <summary>
    /// 機雷敷設型（機雷とクラスター弾をばらまく）
    /// </summary>
    Miner,

    /// <summary>
    /// 光刃型（2本のレーザーで薙ぎ払う）
    /// </summary>
    Prism,

    /// <summary>
    /// 雷雲型（船のまわりを回りながら、雷撃とプラズマ球を撃つ）
    /// </summary>
    Storm,

    /// <summary>
    /// 強襲型（一気に回り込んで、刃と狙撃で攻める。耐久は低い）
    /// </summary>
    Reaper,

    /// <summary>
    /// 疫病型（毒霧と追尾ミサイル）
    /// </summary>
    Plague,

    /// <summary>
    /// 主砲型（長く溜めて、極太のレーザーを放つ）
    /// </summary>
    Cannon,

    /// <summary>
    /// 皇帝機（火炎・レーザー・ミサイルをすべて積む）
    /// </summary>
    Emperor,
}

/// <summary>
/// 出現時に敵へ掛ける強化
/// </summary>
/// <param name="HpMultiplier">耐久の倍率</param>
/// <param name="SpdMultiplier">移動速度の倍率</param>
/// <param name="GunCount">使う武器の数（0 ならすべて）</param>
/// <param name="LeaderOnly">群れの先頭だけが武器を使うか（ほかは撃たずに突っ込む）</param>
public readonly record struct EnemyBuff(float HpMultiplier, float SpdMultiplier, int GunCount, bool LeaderOnly = false)
{
    /// <summary>
    /// 強化なし（武器1つ）
    /// </summary>
    public static readonly EnemyBuff None = new(1f, 1f, 1);

    /// <summary>
    /// すべての武器を使う
    /// </summary>
    public const int ALL_GUNS = 0;
}

/// <summary>
/// 経過時間に応じた敵の出現ルール（脅威レベル・解放される敵・出現間隔・強化・ボスの周期）。
/// ステージを渡すと、よく出る敵と強さの倍率が反映される（省くと最初のステージと同じ）
/// </summary>
public static class EnemyWave
{
    /// <summary>
    /// 脅威レベルが1上がるまでの秒数
    /// </summary>
    public const float LEVEL_DURATION = 60f;

    /// <summary>
    /// 脅威レベルの上限
    /// </summary>
    public const int MAX_LEVEL = 99;

    /// <summary>
    /// 出現間隔と移動速度の強化が止まるレベル。
    /// ここから先は耐久と攻撃力だけが加速度的に上がり、船をどれだけ強化しても戦闘はいつか終わる
    /// </summary>
    public const int ENDLESS_LEVEL = 15;

    /// <summary>
    /// ENDLESS_LEVEL を超えたとき、1レベルごとに耐久と攻撃力へ掛ける倍率。大きいほど、終わりが決まった時刻に揃う
    /// </summary>
    public const float ENDLESS_GROWTH = 1.08f;

    /// <summary>
    /// レベル0の出現間隔（秒）
    /// </summary>
    public const float BASE_SPAWN_INTERVAL = 1.1f;

    /// <summary>
    /// 1レベルごとに増える、雑魚の出現の頻度（レベル0に対する割合）
    /// </summary>
    public const float SPAWN_RATE_PER_LEVEL = 0.02f;

    /// <summary>
    /// すべての敵（ボスを含む）の耐久に掛ける倍率。硬さをまとめて変えるときに使う
    /// </summary>
    public const float HP_BASE = 1.1f;

    /// <summary>
    /// 1レベルごとに増える耐久（レベル0に対する割合）
    /// </summary>
    public const float HP_PER_LEVEL = 0.06f;

    /// <summary>
    /// 1レベルごとに増える攻撃力（レベル0に対する割合）
    /// </summary>
    public const float ATK_PER_LEVEL = 0.01f;

    /// <summary>
    /// 1レベルごとに増える移動速度（レベル0に対する割合）
    /// </summary>
    public const float SPD_PER_LEVEL = 0.015f;

    /// <summary>
    /// 1レベルごとに増える、機銃が2門になる確率
    /// </summary>
    public const float TWIN_GUN_PER_LEVEL = 0.08f;

    /// <summary>
    /// 1レベルごとに増えるボスの耐久（レベル0に対する割合）
    /// </summary>
    public const float BOSS_HP_PER_LEVEL = 0.05f;

    /// <summary>
    /// ボスが出るたびに増えるボスの耐久（1体目に対する割合）
    /// </summary>
    public const float BOSS_HP_PER_BOSS = 0.15f;

    /// <summary>
    /// 1レベルごとに、SP が溜まりにくくなる度合い（倒す敵が増えても、SPスキルを使える間隔が短くなりすぎないようにする）
    /// </summary>
    public const float SP_DRAG_PER_LEVEL = 0.15f;

    /// <summary>
    /// 最初のボスが来るまでの秒数
    /// </summary>
    public const float FIRST_BOSS_TIME = 100f;

    /// <summary>
    /// ボスを倒してから次のボスが来るまでの秒数
    /// </summary>
    public const float BOSS_INTERVAL = 120f;

    /// <summary>
    /// WARNING を出してからボスが現れるまでの秒数
    /// </summary>
    public const float WARNING_DURATION = 3f;

    /// <summary>
    /// ボス戦中の雑魚の出現頻度（通常時に対する割合）
    /// </summary>
    public const float BOSS_FIGHT_SPAWN_RATE = 0.35f;

    /// <summary>
    /// ステージでよく出る敵の、出現の重みの倍率
    /// </summary>
    public const float FEATURED_WEIGHT = 3f;

    /// <summary>
    /// そのステージでの解放レベル（よく出る敵は半分のレベルから出る）
    /// </summary>
    public static int UnlockLevel(EnemyKind kind, StageDefinition? stage) =>
        IsFeatured(kind, stage) ? UnlockLevel(kind) / 2 : UnlockLevel(kind);

    /// <summary>
    /// そのステージでの出現の重み
    /// </summary>
    public static float Weight(EnemyKind kind, StageDefinition? stage) =>
        Weight(kind) * (IsFeatured(kind, stage) ? FEATURED_WEIGHT : 1f);

    private static bool IsFeatured(EnemyKind kind, StageDefinition? stage) => stage?.Featured.Contains(kind) == true;

    /// <summary>
    /// 敵の種類ごとの解放レベル
    /// </summary>
    public static int UnlockLevel(EnemyKind kind) => kind switch
    {
        EnemyKind.Normal => 0,
        EnemyKind.SineWave => 1,
        EnemyKind.StopAndGo => 2,
        EnemyKind.Homing => 3,
        EnemyKind.Orbit => 4,
        EnemyKind.Swarm => 2,
        EnemyKind.Kamikaze => 3,
        EnemyKind.Column => 5,
        EnemyKind.Heavy => 6,
        EnemyKind.Squad => 3,
        EnemyKind.Splitter => 4,
        EnemyKind.Leech => 4,
        EnemyKind.Guardian => 5,
        EnemyKind.Lancer => 6,
        EnemyKind.Runner => 3,
        EnemyKind.Gatler or EnemyKind.Spiral => 4,
        EnemyKind.Regenerator => 5,
        EnemyKind.Battery or EnemyKind.Bulwark => 6,
        _ => int.MaxValue,
    };

    /// <summary>
    /// 出現の重み（集団で出るもの・強いものは控えめ）
    /// </summary>
    public static float Weight(EnemyKind kind) => kind switch
    {
        EnemyKind.Normal or EnemyKind.SineWave => 1f,
        EnemyKind.StopAndGo or EnemyKind.Homing => 0.8f,
        EnemyKind.Orbit => 0.7f,
        EnemyKind.Kamikaze => 0.6f,
        EnemyKind.Swarm => 0.45f,
        EnemyKind.Heavy => 0.35f,
        EnemyKind.Column => 0.3f,
        EnemyKind.Splitter or EnemyKind.Leech => 0.5f,
        EnemyKind.Squad => 0.35f,
        EnemyKind.Guardian or EnemyKind.Lancer => 0.3f,
        EnemyKind.Runner or EnemyKind.Spiral => 0.4f,
        EnemyKind.Gatler or EnemyKind.Regenerator => 0.35f,
        EnemyKind.Battery or EnemyKind.Bulwark => 0.3f,
        _ => 0f,
    };

    /// <summary>
    /// 1回に出す数（集団で出る敵）
    /// </summary>
    public static int GroupSize(EnemyKind kind) => kind switch
    {
        EnemyKind.Swarm => 7,
        EnemyKind.Column => 4,
        EnemyKind.Squad => SquadFormation.COUNT,
        _ => 1,
    };

    /// <summary>
    /// 倒したときに分かれる敵と数（分かれなければ null）
    /// </summary>
    public static (EnemyKind Kind, int Count)? SplitOf(EnemyKind? kind) => kind == EnemyKind.Splitter ? (EnemyKind.Fragment, SPLIT_COUNT) : null;

    /// <summary>
    /// 同時にいられる雑魚の数の上限。超える出現は、倒して空きができるまで待つ（ボスと、倒した敵の分裂には掛からない）
    /// </summary>
    public const int MAX_ALIVE = 40;

    /// <summary>
    /// 分裂体の数
    /// </summary>
    public const int SPLIT_COUNT = 3;

    /// <summary>
    /// 分裂体が出るときの、中心からの距離（px）
    /// </summary>
    private const float SPLIT_SPACING = 14f;

    /// <summary>
    /// 分裂体の隊形
    /// </summary>
    public static IReadOnlyList<Godot.Vector2> SplitOffsets(int count)
    {
        var offsets = new Godot.Vector2[count];
        FillRing(offsets, 0, count, SPLIT_SPACING);
        return offsets;
    }

    /// <summary>
    /// 初めて出会える脅威レベル（分裂体は、元の敵と同じ）
    /// </summary>
    public static int AppearLevel(EnemyKind kind) => UnlockLevel(kind == EnemyKind.Fragment ? EnemyKind.Splitter : kind);

    /// <summary>
    /// 雑魚が群れで出始めるレベル（画面の表示では LV 10）
    /// </summary>
    public const int CROWD_LEVEL = 9;

    /// <summary>
    /// 群れの数が1つ増えるまでのレベル
    /// </summary>
    public const int CROWD_STEP = 2;

    /// <summary>
    /// 群れの数の上限
    /// </summary>
    public const int CROWD_MAX = 4;

    /// <summary>
    /// 軍隊型が最も多いときの数
    /// </summary>
    public const int SWARM_MAX = 13;

    /// <summary>
    /// 群れの間隔（px）
    /// </summary>
    public const float CROWD_SPACING = 40f;

    /// <summary>
    /// そのレベルで1回に出す数。CROWD_LEVEL からは雑魚も群れになり、まとめて壊せるようになる
    /// </summary>
    public static int GroupSize(EnemyKind kind, int level)
    {
        if (level < CROWD_LEVEL)
        {
            return GroupSize(kind);
        }
        int step = (level - CROWD_LEVEL) / CROWD_STEP;
        return kind switch
        {
            EnemyKind.Normal or EnemyKind.SineWave or EnemyKind.Homing or EnemyKind.Kamikaze or EnemyKind.Leech => Math.Min(2 + step, CROWD_MAX),
            EnemyKind.Swarm => Math.Min(GroupSize(kind) + 2 * (1 + step), SWARM_MAX),
            _ => GroupSize(kind),
        };
    }

    /// <summary>
    /// ふだんは1体で出る敵が、群れになっているか（撃つのは先頭だけにして、弾と攻撃の合計を増やさない）
    /// </summary>
    public static bool IsCrowd(EnemyKind kind, int level) => GroupSize(kind) == 1 && GroupSize(kind, level) > 1;

    /// <summary>
    /// 群れの1体ぶんの耐久の倍率。数が増えたぶん1体を脆くして、合計の耐久は同じにする
    /// </summary>
    public static float CrowdHpMultiplier(EnemyKind kind, int level) => GroupSize(kind) / (float)GroupSize(kind, level);

    /// <summary>
    /// 軍隊型の隊形の間隔（px）
    /// </summary>
    public const float SWARM_SPACING = 30f;

    /// <summary>
    /// 集団の隊形（出現位置からのずれ）。軍隊型は中央1機の周りを囲む。隊列型は同じ位置から順に出る。それ以外の群れは輪になる
    /// </summary>
    public static IReadOnlyList<Godot.Vector2> FormationOffsets(EnemyKind kind, int level = 0)
    {
        int count = GroupSize(kind, level);
        var offsets = new Godot.Vector2[count];
        if (kind == EnemyKind.Swarm)
        {
            // 中央1機のまわりを6機が囲み、残りはその外側をまわりこむ
            FillRing(offsets, 1, Math.Min(count, SWARM_RING + 1), SWARM_SPACING);
            FillRing(offsets, SWARM_RING + 1, count, SWARM_SPACING * 2f);
        }
        else if (kind == EnemyKind.Squad)
        {
            for (int i = 0; i < count; i++)
            {
                offsets[i] = SquadFormation.SlotAt(i, 0f);
            }
        }
        else if (kind != EnemyKind.Column && count > 1)
        {
            FillRing(offsets, 0, count, CROWD_SPACING);
        }
        return offsets;
    }

    /// <summary>
    /// 軍隊型の内側の輪の数
    /// </summary>
    private const int SWARM_RING = 6;

    /// <summary>
    /// from から to の手前までを、半径 radius の輪に等間隔で並べる
    /// </summary>
    private static void FillRing(Godot.Vector2[] offsets, int from, int to, float radius)
    {
        for (int i = from; i < to; i++)
        {
            offsets[i] = Godot.Vector2.FromAngle((i - from) * MathF.Tau / (to - from)) * radius;
        }
    }

    /// <summary>
    /// 増援の数（集団で出る敵は隊形のとおり）
    /// </summary>
    public const int REINFORCEMENT_COUNT = 3;

    /// <summary>
    /// 増援の間隔（px）
    /// </summary>
    private const float REINFORCEMENT_SPACING = 70f;

    /// <summary>
    /// ボスが呼ぶ増援の隊形
    /// </summary>
    public static IReadOnlyList<Godot.Vector2> ReinforcementOffsets(EnemyKind kind) => GroupSize(kind) > 1
        ? FormationOffsets(kind)
        : Enumerable.Range(0, REINFORCEMENT_COUNT)
            .Select(i => new Godot.Vector2((i - (REINFORCEMENT_COUNT - 1) / 2f) * REINFORCEMENT_SPACING, 0f))
            .ToArray();

    /// <summary>
    /// そのレベルで出す敵の種類を、重みに従って選ぶ
    /// </summary>
    public static EnemyKind PickKind(int level, Random random, StageDefinition? stage = null)
    {
        IReadOnlyList<EnemyKind> kinds = Unlocked(level, stage);
        float total = kinds.Sum(kind => Weight(kind, stage));
        double roll = random.NextDouble() * total;
        foreach (EnemyKind kind in kinds)
        {
            roll -= Weight(kind, stage);
            if (roll < 0)
            {
                return kind;
            }
        }
        return kinds[^1];
    }

    /// <summary>
    /// 経過時間（秒）の脅威レベル
    /// </summary>
    public static int LevelAt(float elapsed) =>
        Math.Clamp((int)(Math.Max(0f, elapsed) / LEVEL_DURATION), 0, MAX_LEVEL);

    /// <summary>
    /// そのレベルで出現する敵の種類
    /// </summary>
    public static IReadOnlyList<EnemyKind> Unlocked(int level, StageDefinition? stage = null) =>
        Enum.GetValues<EnemyKind>().Where(kind => UnlockLevel(kind, stage) <= level).ToArray();

    /// <summary>
    /// 雑魚の出現間隔（秒）。レベルが上がるほど短い
    /// </summary>
    public static float SpawnInterval(int level) => BASE_SPAWN_INTERVAL / (1f + SPAWN_RATE_PER_LEVEL * Math.Min(level, ENDLESS_LEVEL));

    /// <summary>
    /// 敵の耐久の倍率
    /// </summary>
    public static float HpMultiplier(int level) => HP_BASE * (1f + HP_PER_LEVEL * level) * Endless(level);

    /// <summary>
    /// 敵の移動速度の倍率
    /// </summary>
    public static float SpdMultiplier(int level) => 1f + SPD_PER_LEVEL * Math.Min(level, ENDLESS_LEVEL);

    /// <summary>
    /// 敵の攻撃力の倍率（敵の弾すべてに掛かる）
    /// </summary>
    public static float AtkMultiplier(int level, StageDefinition? stage = null) =>
        (1f + ATK_PER_LEVEL * level) * Endless(level) * (stage?.AtkMultiplier ?? 1f);

    /// <summary>
    /// エナジーコア1つで溜まる SP の倍率
    /// </summary>
    public static float SpGainMultiplier(int level) => 1f / (1f + SP_DRAG_PER_LEVEL * level);

    /// <summary>
    /// 機銃が2門になる確率（レベル3から少しずつ増える）
    /// </summary>
    public static float TwinGunChance(int level) => Math.Clamp((level - 2) * TWIN_GUN_PER_LEVEL, 0f, 0.8f);

    /// <summary>
    /// 雑魚1体ぶんの強化を決める（群れの数による耐久の調整を含む）
    /// </summary>
    public static EnemyBuff RollBuff(EnemyKind kind, int level, Random random, StageDefinition? stage = null)
    {
        EnemyBuff buff = RollBuff(level, random, stage);
        return buff with
        {
            HpMultiplier = buff.HpMultiplier * CrowdHpMultiplier(kind, level),
            LeaderOnly = IsCrowd(kind, level),
        };
    }

    /// <summary>
    /// 雑魚1体ぶんの強化を決める
    /// </summary>
    public static EnemyBuff RollBuff(int level, Random random, StageDefinition? stage = null) =>
        new(HpMultiplier(level) * (stage?.HpMultiplier ?? 1f), SpdMultiplier(level), random.NextDouble() < TwinGunChance(level) ? 2 : 1);

    /// <summary>
    /// ステージのボスの順番を混ぜる
    /// </summary>
    /// <param name="bosses">ステージのボス</param>
    /// <param name="last">直前に出たボス（続けて出さないよう、先頭にしない。いなければ null）</param>
    /// <param name="random">乱数</param>
    public static IReadOnlyList<BossKind> ShuffleBosses(IReadOnlyList<BossKind> bosses, BossKind? last, Random random)
    {
        BossKind[] order = bosses.OrderBy(_ => random.Next()).ToArray();
        return order.Length > 1 && order[0] == last ? order.Skip(1).Append(order[0]).ToArray() : order;
    }

    /// <summary>
    /// ボスの強化（倒すたびに耐久が上がる。武器はすべて使う）
    /// </summary>
    /// <param name="bossCount">これまでに出たボスの数</param>
    /// <param name="level">現在の脅威レベル</param>
    /// <param name="stage">ステージ</param>
    public static EnemyBuff BossBuff(int bossCount, int level, StageDefinition? stage = null) =>
        new(HP_BASE * (stage?.HpMultiplier ?? 1f) * (1f + BOSS_HP_PER_BOSS * bossCount) * (1f + BOSS_HP_PER_LEVEL * level) * Endless(level), 1f, EnemyBuff.ALL_GUNS);

    /// <summary>
    /// 終盤の強化の倍率（ENDLESS_LEVEL までは1）
    /// </summary>
    private static float Endless(int level) => MathF.Pow(ENDLESS_GROWTH, Math.Max(0, level - ENDLESS_LEVEL));

    /// <summary>
    /// 脅威レベルの表示
    /// </summary>
    public static string LevelText(int level) => $"THREAT LV {level + 1}";
}
