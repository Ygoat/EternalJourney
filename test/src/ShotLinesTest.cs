namespace EternalJourney.Cores.Models.Research;

using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

/// <summary>
/// 研究「多連射」で増える射線の確認
/// </summary>
public class ShotLinesTest : TestClass
{
    public ShotLinesTest(Node testScene) : base(testScene) { }

    private static ResearchBonus Take(int count, ResearchRarity rarity = ResearchRarity.Rare) =>
        Enumerable.Range(0, count).Aggregate(new ResearchBonus(),
            (bonus, _) => bonus.Apply(new ResearchCard(ResearchCardType.MultiShot, rarity)));

    /// <summary>
    /// 3本・5本と増え、その後は本数が変わらず、すべての射線の弾が強くなる
    /// </summary>
    [Test]
    public void LinesGrowToFiveThenBulletsGetStronger()
    {
        Enumerable.Range(0, 5).Select(count => 1 + ShotLines.For(Take(count), 1).Sides).ShouldBe(Lines);
        ShotLines.For(Take(2), 1).Power.ShouldBe(1f);
        ShotLines.For(Take(3), 1).Power.ShouldBe(1.15f, 0.001f);
        ShotLines.For(Take(4), 1).Power.ShouldBe(1.3f, 0.001f);
        ShotLines.For(Take(4), 1).Size.ShouldBeGreaterThan(ShotLines.For(Take(3), 1).Size);
        // 増えた射線の割合は変わらない（本線と一緒に強くなる）
        ShotLines.For(Take(4), 1).SideRate.ShouldBe(ShotLines.For(Take(1), 1).SideRate);
    }

    private static readonly int[] Lines = { 1, 3, 5, 5, 5 };

    /// <summary>
    /// どの武器に何枚取っても、射線は上限を超えない。1枚ごとに必ず強くなる
    /// </summary>
    [Test]
    public void NeverMoreThanTheLimitAndAlwaysStronger()
    {
        foreach (WeaponDefinition weapon in WeaponCatalog.All)
        {
            int native = weapon.Spec.Pellets;
            for (int count = 1; count <= 12; count++)
            {
                ShotLines lines = ShotLines.For(Take(count, ResearchRarity.Epic), native);
                (native + lines.Sides).ShouldBeLessThanOrEqualTo(ShotLines.MAX_LINES);
                lines.DamageScale(native).ShouldBeGreaterThan(
                    ShotLines.For(Take(count - 1, ResearchRarity.Epic), native).DamageScale(native));
            }
        }
    }

    /// <summary>
    /// 増えた射線の威力は、取った中で一番高いレアリティで決まる
    /// </summary>
    [Test]
    public void BestRarityDecidesTheExtraLines()
    {
        ResearchBonus bonus = Take(1, ResearchRarity.Legendary).Apply(new ResearchCard(ResearchCardType.MultiShot, ResearchRarity.Rare));
        ShotLines.For(bonus, 1).SideRate.ShouldBe(0.6f, 0.001f);
        (Take(1, ResearchRarity.Epic) + Take(1)).LineCards.ShouldBe(2);
        (Take(1, ResearchRarity.Epic) + Take(1)).LineSideRate.ShouldBe(0.4f, 0.001f);
    }

    /// <summary>
    /// 左右に同じだけ開く
    /// </summary>
    [Test]
    public void ExtraLinesOpenEvenly()
    {
        ShotLines.SideAngle(1).ShouldBe(-ShotLines.SideAngle(0));
        ShotLines.SideAngle(2).ShouldBe(ShotLines.SideAngle(0) * 2f, 0.001f);
        ShotLines.SideAngle(0, 0.2f).ShouldBe(ShotLines.SideAngle(0) + 0.2f, 0.001f);
    }

    /// <summary>
    /// カードには、次の1枚で起きることを書く
    /// </summary>
    [Test]
    public void DescribesTheNextCard()
    {
        var weapons = new[] { WeaponType.Laser };
        ShotLines.DescribeNext(Take(0), ResearchRarity.Rare, weapons).ShouldBe(("3本", "射線の数 増えた分は威力30%"));
        ShotLines.DescribeNext(Take(1), ResearchRarity.Rare, weapons).Value.ShouldBe("5本");
        ShotLines.DescribeNext(Take(2), ResearchRarity.Epic, weapons).Value.ShouldBe("+25%");
    }
}
