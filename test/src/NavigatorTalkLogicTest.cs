namespace EternalJourney.Navigator.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Navigators;
using EternalJourney.Cores.Models.Research;
using Godot;
using Shouldly;

public class NavigatorTalkLogicTest : TestClass
{
    public NavigatorTalkLogicTest(Node testScene) : base(testScene) { }

    private static NavigatorTalkLogic Create(IBattleRepo battleRepo, List<string> spoken, Action? finished = null)
    {
        var logic = new NavigatorTalkLogic();
        logic.Set(battleRepo);
        logic.Set(new Random(5));
        logic.Bind()
            .OnOutput((in NavigatorTalkLogic.Output.Spoken o) =>
            {
                o.Name.ShouldBe(NavigatorCatalog.NAME);
                spoken.Add(o.Line);
            })
            .OnOutput((in NavigatorTalkLogic.Output.Finished _) => finished?.Invoke());
        logic.Start<NavigatorTalkState.Quiet>();
        return logic;
    }

    private static void Wait(NavigatorTalkLogic logic, float seconds)
    {
        for (float time = 0f; time < seconds; time += 0.5f)
        {
            logic.Input(new NavigatorTalkLogic.Input.Tick(0.5f));
        }
    }

    [Test]
    public void EveryCueHasLinesThatFit()
    {
        foreach (NavigatorCue cue in Enum.GetValues<NavigatorCue>())
        {
            IReadOnlyList<string> lines = NavigatorCatalog.Lines(cue);
            lines.Count.ShouldBeGreaterThanOrEqualTo(2);
            // 通信の枠に収まる長さ（2行まで）
            lines.ShouldAllBe(line => line.Split('\n', StringSplitOptions.None).Length <= 2);
            lines.SelectMany(line => line.Split('\n')).ShouldAllBe(row => row.Length <= 15);
        }
    }

    [Test]
    public void SpeaksWhenTheShipArrives()
    {
        using var battleRepo = new BattleRepo();
        var spoken = new List<string>();
        NavigatorTalkLogic logic = Create(battleRepo, spoken);
        battleRepo.NotifyShipArrived(Vector2.Zero);
        spoken.Count.ShouldBe(1);
        NavigatorCatalog.Lines(NavigatorCue.BattleStarted).ShouldContain(spoken[0]);
        logic.Dispose();
    }

    [Test]
    public void SpeaksThenKeepsQuietForTwelveSeconds()
    {
        using var battleRepo = new BattleRepo();
        var spoken = new List<string>();
        int finished = 0;
        NavigatorTalkLogic logic = Create(battleRepo, spoken, () => finished++);

        battleRepo.NotifyBossWarning(BossKind.Flagship);
        spoken.Count.ShouldBe(1);
        Wait(logic, NavigatorTalkLogic.SHOW_TIME);
        finished.ShouldBe(1);
        // 12秒たつまでは、別のきっかけでも話さない
        battleRepo.NotifyBossDefeated();
        spoken.Count.ShouldBe(1);
        Wait(logic, NavigatorTalkLogic.MIN_INTERVAL - NavigatorTalkLogic.SHOW_TIME);
        battleRepo.NotifyBossDefeated();
        spoken.Count.ShouldBe(2);
        logic.Dispose();
    }

    [Test]
    public void SameCueWaitsLongerAndNeverRepeatsTheLine()
    {
        using var battleRepo = new BattleRepo();
        var spoken = new List<string>();
        NavigatorTalkLogic logic = Create(battleRepo, spoken);

        battleRepo.NotifyShipHpChanged(50f, 100f);
        spoken.ShouldBeEmpty();
        battleRepo.NotifyShipHpChanged(20f, 100f);
        spoken.Count.ShouldBe(1);
        Wait(logic, 30f);
        battleRepo.NotifyShipHpChanged(10f, 100f);
        spoken.Count.ShouldBe(1);
        Wait(logic, 30f);
        battleRepo.NotifyShipHpChanged(0f, 100f);
        spoken.Count.ShouldBe(1);
        for (int i = 1; i < 12; i++)
        {
            battleRepo.NotifyShipHpChanged(10f, 100f);
            spoken.Count.ShouldBe(i + 1);
            spoken[i].ShouldNotBe(spoken[i - 1]);
            Wait(logic, NavigatorTalkLogic.SAME_CUE_INTERVAL);
        }
        logic.Dispose();
    }

    [Test]
    public void OnlyRareCardsAreCheered()
    {
        using var battleRepo = new BattleRepo();
        var spoken = new List<string>();
        NavigatorTalkLogic logic = Create(battleRepo, spoken);
        ResearchCardType type = ResearchCardCatalog.All[0].Type;

        battleRepo.ApplyResearchCard(new ResearchCard(type, ResearchRarity.Epic));
        spoken.ShouldBeEmpty();
        battleRepo.ApplyResearchCard(new ResearchCard(type, ResearchRarity.Legendary));
        spoken.Count.ShouldBe(1);
        logic.Dispose();
    }
}
