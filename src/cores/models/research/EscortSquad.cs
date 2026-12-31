namespace EternalJourney.Cores.Models.Research;

using System;

/// <summary>
/// 研究「護衛機」の編隊。カードを取るたびに1機ずつ増え、レーザーの威力も上がる。
/// MAX_DRONES 機に届いた後は、威力だけが上がる
/// </summary>
/// <param name="Drones">機体の数（0 なら、いない）</param>
/// <param name="Atk">1機のレーザーが1回に与えるダメージ</param>
public readonly record struct EscortSquad(int Drones, float Atk)
{
    /// <summary>
    /// 機体の数の上限
    /// </summary>
    public const int MAX_DRONES = 4;

    /// <summary>
    /// 一番強いカード以外が、威力に足す割合（機体も増えるので、そのまま足すと伸びすぎる）
    /// </summary>
    private const float STACK_RATE = 0.4f;

    /// <summary>
    /// 今の研究での編隊
    /// </summary>
    public static EscortSquad For(in ResearchBonus bonus) => new(
        Math.Min(bonus.EscortCards, MAX_DRONES),
        bonus.EscortBest + ((bonus.EscortAtk - bonus.EscortBest) * STACK_RATE));

    /// <summary>
    /// 編隊全体が1回に与えるダメージ
    /// </summary>
    public float Total => Drones * Atk;

    /// <summary>
    /// 次の1枚で何が起きるかの説明
    /// </summary>
    /// <param name="bonus">今の研究の累計</param>
    /// <param name="rarity">カードのレアリティ</param>
    /// <returns>大きく出す数値と、その説明</returns>
    public static (string Value, string Subject) DescribeNext(in ResearchBonus bonus, ResearchRarity rarity)
    {
        EscortSquad now = For(bonus);
        EscortSquad next = For(bonus.Apply(new ResearchCard(ResearchCardType.Escort, rarity)));
        string atk = now.Drones == 0 ? $"威力{next.Atk:0.#}" : $"威力{now.Atk:0.#}→{next.Atk:0.#}";
        return next.Drones > now.Drones
            ? ($"{next.Drones}機", $"護衛機の数 レーザーの{atk}")
            : ($"+{next.Atk - now.Atk:0.#}", $"護衛機{next.Drones}機の{atk}");
    }
}
