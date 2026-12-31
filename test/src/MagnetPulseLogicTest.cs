namespace EternalJourney.MagnetPulse.State;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using Godot;
using Shouldly;

public class MagnetPulseLogicTest : TestClass
{
    public MagnetPulseLogicTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 1回分の波を最後まで広げ、出てきた半径と届く距離を集める
    /// </summary>
    private static List<MagnetPulseLogic.Output.Expanded> RunPulse(BattleRepo repo, out int ended)
    {
        var logic = new MagnetPulseLogic();
        logic.Set<IBattleRepo>(repo);
        logic.Set(new MagnetPulseLogic.Settings(1f, 300f, 600f));
        var waves = new List<MagnetPulseLogic.Output.Expanded>();
        int ends = 0;
        logic.Bind()
            .OnOutput((in MagnetPulseLogic.Output.Expanded o) => waves.Add(o))
            .OnOutput((in MagnetPulseLogic.Output.Ended _) => ends++);
        logic.Start<MagnetPulseState.Waiting>();
        for (int i = 0; i < 110; i++)
        {
            logic.Input(new MagnetPulseLogic.Input.PhysicsProcess(1.0 / 60.0));
        }
        logic.Dispose();
        ended = ends;
        return waves;
    }

    /// <summary>
    /// 波は広がりながら、届く距離も伝える（範囲の点線を描くため）。研究で広がると、届く距離も伸びる
    /// </summary>
    [Test]
    public void PulseTellsHowFarItReaches()
    {
        using var repo = new BattleRepo();
        List<MagnetPulseLogic.Output.Expanded> waves = RunPulse(repo, out int ended);
        waves.ShouldNotBeEmpty();
        waves.ShouldAllBe(w => w.Reach == 300f && w.Radius <= w.Reach);
        waves.Zip(waves.Skip(1)).ShouldAllBe(pair => pair.Second.Radius > pair.First.Radius);
        // 始めの待機と、広がり終えたとき
        ended.ShouldBe(2);

        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.ScrapRangeUp, ResearchRarity.Rare));
        RunPulse(repo, out _)[^1].Reach.ShouldBe(300f * repo.Research.Value.ScrapRangeMultiplier, 0.01f);
    }
}
