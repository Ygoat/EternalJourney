namespace EternalJourney.UiFx;

using System;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Status;
using Godot;
using Shouldly;

public class StatusTextTest : TestClass
{
    public StatusTextTest(Node testScene) : base(testScene) { }

    [Test]
    public void NamesGetTheColorOfTheStatus()
    {
        foreach (StatusElement element in Enum.GetValues<StatusElement>())
        {
            string name = StatusElements.NameOf(element);
            string hex = EffectColors.Of(element).ToHtml(false);
            StatusText.Colorize($"敵を「{name}」にする").ShouldBe($"敵を「[color=#{hex}]{name}[/color]」にする");
            StatusText.ColorOf(name).ShouldBe(EffectColors.Of(element));
        }
    }

    [Test]
    public void OtherTextStaysAsItIs()
    {
        StatusText.Colorize("貫通・爆発").ShouldBe("貫通・爆発");
        // 武器の名前の一部には付けない
        StatusText.Colorize("腐食レーザー").ShouldBe("腐食レーザー");
        StatusText.ColorOf("腐食レーザー").ShouldBeNull();
        // 角かっこを書式と取りちがえない
        StatusText.Colorize("[b]").ShouldBe("[lb]b]");
    }
}
