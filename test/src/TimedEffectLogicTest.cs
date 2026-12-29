namespace EternalJourney.Common.StatusEffect.State;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class TimedEffectLogicTest : TestClass
{
    public TimedEffectLogicTest(Node testScene) : base(testScene) { }

    [Test]
    public void EffectStartsExpiresAndCanBeExtended()
    {
        var logic = new TimedEffectLogic();
        int started = 0;
        int ended = 0;
        using var binding = logic.Bind();
        binding
            .OnOutput((in TimedEffectLogic.Output.Started _) => started++)
            .OnOutput((in TimedEffectLogic.Output.Ended _) => ended++);
        logic.Start<TimedEffectState.Inactive>();

        logic.Input(new TimedEffectLogic.Input.Apply(2f));
        started.ShouldBe(1);
        logic.Input(new TimedEffectLogic.Input.Process(1.5f));
        // 重ねがけで残り時間が延びる（開始は1回のまま）
        logic.Input(new TimedEffectLogic.Input.Apply(2f));
        started.ShouldBe(1);
        logic.Input(new TimedEffectLogic.Input.Process(1.5f));
        ended.ShouldBe(0);
        logic.Input(new TimedEffectLogic.Input.Process(0.6f));
        ended.ShouldBe(1);
        logic.State.ShouldBeOfType<TimedEffectState.Inactive>();

        logic.Input(new TimedEffectLogic.Input.Apply(5f));
        logic.Input(new TimedEffectLogic.Input.Remove());
        ended.ShouldBe(2);
        logic.Dispose();
    }

    [Test]
    public void TicksAtIntervalEvenWhenReapplied()
    {
        var logic = new TimedEffectLogic();
        int ticks = 0;
        using var binding = logic.Bind();
        binding.OnOutput((in TimedEffectLogic.Output.Ticked _) => ticks++);
        logic.Start<TimedEffectState.Inactive>();

        // 掛け続けても、間隔の数え直しは起きない（火炎を浴び続けると毒が回らない、を防ぐ）
        logic.Input(new TimedEffectLogic.Input.Apply(3f, 1f));
        for (int i = 0; i < 5; i++)
        {
            logic.Input(new TimedEffectLogic.Input.Process(0.5f));
            logic.Input(new TimedEffectLogic.Input.Apply(3f, 1f));
        }
        ticks.ShouldBe(2);

        // 間隔なしなら起きない
        logic.Input(new TimedEffectLogic.Input.Remove());
        logic.Input(new TimedEffectLogic.Input.Apply(3f));
        logic.Input(new TimedEffectLogic.Input.Process(2f));
        ticks.ShouldBe(2);
        logic.Dispose();
    }
}
