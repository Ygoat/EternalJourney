namespace EternalJourney.BattleUI.State;

using System.Linq;
using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class DamageLevelTest : TestClass
{
    public DamageLevelTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 積み上がるほど段階が上がり、飛ばさずにどの段階にも届く
    /// </summary>
    [Test]
    public void LevelRisesAsDamagePilesUp()
    {
        int[] levels = Enumerable.Range(0, 20_000).Select(damage => DamageLevel.Of(damage)).ToArray();

        levels[0].ShouldBe(0);
        levels.ShouldBeInOrder(SortDirection.Ascending);
        levels.Distinct().ShouldBe(Enumerable.Range(0, DamageLevel.Max + 1));
    }

    /// <summary>
    /// 積み上がるのが見えるよう、100万までは1の位まで出す
    /// </summary>
    [Test]
    public void DamageTextKeepsEveryDigit()
    {
        BattleUILogic.DamageText(0).ShouldBe("0");
        BattleUILogic.DamageText(12_345).ShouldBe("12,345");
        BattleUILogic.DamageText(1_234_567).ShouldBe("1.23M");
    }
}
