namespace EternalJourney.Cores.Utils;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class CompactNumberTest : TestClass
{
    public CompactNumberTest(Node testScene) : base(testScene) { }

    [Test]
    public void SmallNumbersAreShownAsTheyAre()
    {
        CompactNumber.Of(0).ShouldBe("0");
        CompactNumber.Of(9_999).ShouldBe("9999");
        CompactNumber.Of(-5).ShouldBe("-5");
    }

    [Test]
    public void LargeNumbersKeepThreeDigits()
    {
        CompactNumber.Of(10_000).ShouldBe("10.0K");
        CompactNumber.Of(12_399).ShouldBe("12.3K");
        CompactNumber.Of(999_999).ShouldBe("999K");
        CompactNumber.Of(1_000_000).ShouldBe("1.00M");
        CompactNumber.Of(1_239_999).ShouldBe("1.23M");
        CompactNumber.Of(int.MaxValue).ShouldBe("2.14B");
    }
}
