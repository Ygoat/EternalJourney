namespace EternalJourney.Cores.Utils;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class TimeTextTest : TestClass
{
    public TimeTextTest(Node testScene) : base(testScene) { }

    [Test]
    public void FormatsMinutesAndSeconds()
    {
        TimeText.Format(0).ShouldBe("00:00");
        TimeText.Format(59.9).ShouldBe("00:59");
        TimeText.Format(125).ShouldBe("02:05");
        TimeText.Format(3599).ShouldBe("59:59");
        TimeText.Format(3661).ShouldBe("1:01:01");
        TimeText.Format(-3).ShouldBe("00:00");
    }
}
