namespace EternalJourney.Cores.Pooling;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

/// <summary>
/// 作り置きしすぎたものの見分け方の確認
/// </summary>
public class PoolTrimmerTest : TestClass
{
    public PoolTrimmerTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 使っている最中の数は余りにしない。使う数が減ってしばらくすると、持ちすぎた分が余りになる
    /// </summary>
    [Test]
    public void OnlyTheRecentPeakIsKept()
    {
        var trimmer = new PoolTrimmer();
        for (int active = 1; active <= 40; active++)
        {
            trimmer.Acquired(active);
        }
        trimmer.IsSurplus(40).ShouldBeFalse();

        for (int i = 0; i < PoolTrimmer.WINDOW * 2; i++)
        {
            trimmer.Acquired(5);
        }
        trimmer.IsSurplus(40).ShouldBeTrue();
        trimmer.IsSurplus(6).ShouldBeTrue();
        trimmer.IsSurplus(5).ShouldBeFalse();
    }
}
