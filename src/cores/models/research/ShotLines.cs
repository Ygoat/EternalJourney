namespace EternalJourney.Cores.Models.Research;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 研究「多連射」で増える射線。取るたびに左右へ1本ずつ増え、MAX_LINES 本に届いた後は、本数の代わりに各射線の弾が強くなる。
/// 増えた射線は本線より威力が低く、撃つのも SIDE_INTERVAL 回に1回だけ（弾の数と重さを抑える）
/// </summary>
/// <param name="Sides">増えた射線の数（左右の合計）</param>
/// <param name="SideRate">増えた射線の威力（本線に対する割合）</param>
/// <param name="Power">すべての射線に掛かる威力の倍率</param>
/// <param name="Size">すべての射線に掛かる大きさの倍率</param>
public readonly record struct ShotLines(int Sides, float SideRate, float Power, float Size)
{
    /// <summary>
    /// 射線の数の上限（本線を含む）
    /// </summary>
    public const int MAX_LINES = 5;

    /// <summary>
    /// 増えた射線は、本線が何回撃つごとに1回撃つか
    /// </summary>
    public const int SIDE_INTERVAL = 2;

    /// <summary>
    /// となりの射線との角度（度）
    /// </summary>
    public const float ANGLE = 14f;

    /// <summary>
    /// 本数を増やせないカード1枚ごとに大きくなる割合
    /// </summary>
    private const float SIZE_PER_CARD = 0.1f;

    /// <summary>
    /// 大きさの倍率の上限
    /// </summary>
    private const float MAX_SIZE = 1.4f;

    /// <summary>
    /// 1枚で増える射線の数（左右に1本ずつ）
    /// </summary>
    private const int SIDES_PER_CARD = 2;

    /// <summary>
    /// 増えた射線は本線から外れた向きへ飛ぶので、強さを見積もるときは割り引く
    /// </summary>
    private const float SIDE_HIT_RATE = 0.6f;

    /// <summary>
    /// 何も増えていない
    /// </summary>
    public static readonly ShotLines None = new(0, 0f, 1f, 1f);

    /// <summary>
    /// 本数を増やせないときに、カードが上げる威力（Common, Rare, Epic, Legendary の順）
    /// </summary>
    private static readonly float[] _powers = { 0f, 0.15f, 0.25f, 0.4f };

    /// <summary>
    /// 本数を増やせないときに、カードが上げる威力
    /// </summary>
    public static float PowerOf(ResearchRarity rarity) => _powers[Math.Min((int)rarity, _powers.Length - 1)];

    /// <summary>
    /// 今の研究で、その武器の射線がどうなるか
    /// </summary>
    /// <param name="bonus">研究の累計</param>
    /// <param name="native">もともと1回に撃つ数（拡散弾などは複数）</param>
    public static ShotLines For(in ResearchBonus bonus, int native)
    {
        if (bonus.LineCards == 0)
        {
            return None;
        }
        int adding = Math.Min(bonus.LineCards, AddableCards(native));
        int rest = bonus.LineCards - adding;
        // どのカードが先に来たかで差が出ないよう、余った枚数ぶんの威力は平均で数える
        return new ShotLines(
            adding * SIDES_PER_CARD,
            adding > 0 ? bonus.LineSideRate : 0f,
            1f + bonus.LinePower * rest / bonus.LineCards,
            Math.Min(MAX_SIZE, 1f + SIZE_PER_CARD * rest));
    }

    /// <summary>
    /// 本数を増やせるカードの枚数
    /// </summary>
    private static int AddableCards(int native) => Math.Max(0, (MAX_LINES - native) / SIDES_PER_CARD);

    /// <summary>
    /// 増えた射線も撃つ回か（最初の1回は撃つ）
    /// </summary>
    /// <param name="shot">何回目の射撃か（0 から）</param>
    public static bool FiresSides(int shot) => shot % SIDE_INTERVAL == 0;

    /// <summary>
    /// 増えた射線の、本線からの角度（ラジアン。左右交互に外側へ広がる）
    /// </summary>
    /// <param name="index">増えた射線の番号</param>
    /// <param name="fan">本線がもともと広がっている角度の半分（ラジアン。この外側に足す）</param>
    public static float SideAngle(int index, float fan = 0f)
    {
        float angle = fan + (((index / 2) + 1) * ANGLE * MathF.PI / 180f);
        return index % 2 == 0 ? angle : -angle;
    }

    /// <summary>
    /// 何も増えていないときと比べた、おおよその火力の倍率
    /// </summary>
    public float DamageScale(int native) => Power * (1f + Sides * SideRate * SIDE_HIT_RATE / SIDE_INTERVAL / native);

    /// <summary>
    /// 射線が増える種類の武器か（放射は、もともと広い範囲を焼く）
    /// </summary>
    public static bool Affects(WeaponDefinition weapon) => weapon.Kind != WeaponKind.Flame;

    /// <summary>
    /// 次の1枚で何が起きるかの説明
    /// </summary>
    /// <param name="bonus">今の研究の累計</param>
    /// <param name="rarity">カードのレアリティ</param>
    /// <param name="weapons">積んでいる武器</param>
    /// <returns>大きく出す数値と、その説明</returns>
    public static (string Value, string Subject) DescribeNext(
        in ResearchBonus bonus, ResearchRarity rarity, IReadOnlyList<WeaponType> weapons)
    {
        ResearchBonus next = bonus.Apply(new ResearchCard(ResearchCardType.MultiShot, rarity));
        // 本数が増える武器が1つでもあれば、増えることを伝える
        int native = weapons.Select(WeaponCatalog.Get).Where(Affects).Select(weapon => weapon.Spec.Pellets).DefaultIfEmpty(1).Min();
        ShotLines after = For(next, native);
        return after.Sides > For(bonus, native).Sides
            ? ($"{native + after.Sides}本", $"射線の数 増えた分は威力{after.SideRate * 100f:0}%")
            : ($"+{PowerOf(rarity) * 100f:0}%", "全射線の威力 弾も大きく");
    }
}
