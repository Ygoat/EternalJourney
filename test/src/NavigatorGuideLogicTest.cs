namespace EternalJourney.Navigator.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Navigators;
using Godot;
using Shouldly;

public class NavigatorGuideLogicTest : TestClass
{
    public NavigatorGuideLogicTest(Node testScene) : base(testScene) { }

    [Test]
    public void EveryScreenHasLinesThatFit()
    {
        foreach (NavigatorGuidance guidance in Enum.GetValues<NavigatorGuidance>())
        {
            // 案内の枠に収まる長さ（2行まで）
            NavigatorCatalog.Lines(guidance).ShouldNotBeEmpty();
            NavigatorCatalog.Lines(guidance).ShouldAllBe(line => line.Split('\n', StringSplitOptions.None).Length <= 2);
            NavigatorCatalog.Lines(guidance).SelectMany(line => line.Split('\n')).ShouldAllBe(row => row.Length <= 18);
        }
    }

    [Test]
    public void AppearsOnceAndSpeaksOnEveryScreen()
    {
        var logic = new NavigatorGuideLogic();
        logic.Set(new Random(5));
        var spoken = new List<string>();
        int appeared = 0;
        int left = 0;
        logic.Bind()
            .OnOutput((in NavigatorGuideLogic.Output.Appeared _) => appeared++)
            .OnOutput((in NavigatorGuideLogic.Output.Spoken o) => spoken.Add(o.Line))
            .OnOutput((in NavigatorGuideLogic.Output.Left _) => left++);
        logic.Start<NavigatorGuideState.Away>();

        // 出ていないときに終わらせても何も起きない（構成をそのまま使う再出撃）
        logic.Input(new NavigatorGuideLogic.Input.Dismiss());
        left.ShouldBe(0);

        foreach (NavigatorGuidance guidance in Enum.GetValues<NavigatorGuidance>())
        {
            logic.Input(new NavigatorGuideLogic.Input.Guide(guidance));
            NavigatorCatalog.Lines(guidance).ShouldContain(spoken[^1]);
        }
        appeared.ShouldBe(1);
        spoken.Count.ShouldBe(Enum.GetValues<NavigatorGuidance>().Length);

        logic.Input(new NavigatorGuideLogic.Input.Dismiss());
        left.ShouldBe(1);
        logic.Input(new NavigatorGuideLogic.Input.Guide(NavigatorGuidance.Stage));
        appeared.ShouldBe(2);
        logic.Dispose();
    }
}
