namespace EternalJourney.BattleEffects.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using Godot;
using Shouldly;

public class BattleEffectsLogicTest : TestClass
{
    public BattleEffectsLogicTest(Node testScene) : base(testScene) { }

    private static (BattleEffectsLogic logic, List<SoundKind> sounds, List<EffectKind> effects) Create(BattleRepo repo)
    {
        var logic = new BattleEffectsLogic();
        logic.Set<IBattleRepo>(repo);
        var sounds = new List<SoundKind>();
        var effects = new List<EffectKind>();
        var binding = logic.Bind();
        binding.OnOutput((in BattleEffectsLogic.Output.PlaySound o) => sounds.Add(o.Kind));
        binding.OnOutput((in BattleEffectsLogic.Output.PlayEffect o) => effects.Add(o.Kind));
        logic.Start<BattleEffectsState.Active>();
        return (logic, sounds, effects);
    }

    [Test]
    public void EventsProduceMatchingSoundsAndEffects()
    {
        using var repo = new BattleRepo();
        var (logic, sounds, effects) = Create(repo);

        repo.AddScrap(BattleRepo.INITIAL_RESEARCH_COST);
        repo.TryStartResearch();
        repo.NotifyGameOver();

        sounds.ShouldBe(new[] { SoundKind.ResearchStarted, SoundKind.GameOver });
        effects.ShouldBeEmpty();
        logic.Dispose();
    }

    [Test]
    public void ShotSoundIsThrottled()
    {
        using var repo = new BattleRepo();
        var (logic, sounds, _) = Create(repo);

        repo.NotifyPlayerWeaponFired();
        repo.NotifyPlayerWeaponFired();
        sounds.FindAll(s => s == SoundKind.Shot).Count.ShouldBe(1);

        // 間隔（0.1秒）が空けば次が鳴る
        logic.Input(new BattleEffectsLogic.Input.Tick(0.15));
        repo.NotifyPlayerWeaponFired();
        sounds.FindAll(s => s == SoundKind.Shot).Count.ShouldBe(2);
        logic.Dispose();
    }

    [Test]
    public void DamagedSoundOnlyWhenHpDecreases()
    {
        using var repo = new BattleRepo();
        var (logic, sounds, _) = Create(repo);

        repo.NotifyShipHpChanged(500f, 500f);
        repo.NotifyShipHpChanged(480f, 500f);
        logic.Input(new BattleEffectsLogic.Input.Tick(1.0));
        repo.NotifyShipHpChanged(490f, 500f);

        sounds.FindAll(s => s == SoundKind.Damaged).Count.ShouldBe(1);
        logic.Dispose();
    }
}
