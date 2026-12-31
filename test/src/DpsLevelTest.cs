namespace EternalJourney.BattleUI.State;

using System.Linq;
using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class DpsLevelTest : TestClass
{
    public DpsLevelTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// DPS が大きいほど段階が上がり、飛ばさずにどの段階にも届く
    /// </summary>
    [Test]
    public void LevelRisesWithDps()
    {
        int[] levels = Enumerable.Range(0, 1000).Select(dps => DpsLevel.Of(dps, 0)).ToArray();

        levels.ShouldBeInOrder(SortDirection.Ascending);
        levels.Distinct().ShouldBe(Enumerable.Range(0, DpsLevel.Max + 1));
    }

    /// <summary>
    /// 境目を少し下回っただけでは下がらず、大きく下回ると下がる
    /// </summary>
    [Test]
    public void LevelDoesNotFlickerAroundTheBorder()
    {
        int border = Enumerable.Range(0, 1000).First(dps => DpsLevel.Of(dps, 0) == 2);

        DpsLevel.Of(border - 1, 2).ShouldBe(2);
        DpsLevel.Of(border - 1, 1).ShouldBe(1);
        DpsLevel.Of(border * 0.7f, 2).ShouldBe(1);
        DpsLevel.Of(0f, DpsLevel.Max).ShouldBe(0);
    }
}
