namespace EternalJourney.BattleEffects.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Audio;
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
    public void BossSwitchesBgm()
    {
        using var repo = new BattleRepo();
        using var appRepo = new AppRepo();
        var logic = new BattleEffectsLogic();
        logic.Set<IBattleRepo>(repo);
        logic.Set<IAppRepo>(appRepo);
        logic.Start<BattleEffectsState.Active>();

        repo.NotifyBossWarning();
        appRepo.Bgm.Value.ShouldBe(BgmTrack.Boss);
        repo.NotifyBossDefeated();
        appRepo.Bgm.Value.ShouldBe(BgmTrack.Battle);
        repo.BossDefeatedCount.ShouldBe(1);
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

    [Test]
    public void HitStopIsThrottled()
    {
        using var repo = new BattleRepo();
        var logic = new BattleEffectsLogic();
        logic.Set<IBattleRepo>(repo);
        int stops = 0;
        using var binding = logic.Bind();
        binding.OnOutput((in BattleEffectsLogic.Output.HitStop _) => stops++);
        logic.Start<BattleEffectsState.Active>();

        repo.ReduceEnemyDurability(100f, 10f, 0f, 0f);
        repo.ReduceEnemyDurability(100f, 10f, 0f, 0f);
        stops.ShouldBe(1);

        logic.Input(new BattleEffectsLogic.Input.Tick(BattleEffectsLogic.HIT_STOP_INTERVAL + 0.01));
        repo.ReduceEnemyDurability(100f, 10f, 0f, 0f);
        stops.ShouldBe(2);
        logic.Dispose();
    }

    [Test]
    public void ScreenShakeGrowsWithDamage()
    {
        using var repo = new BattleRepo();
        var logic = new BattleEffectsLogic();
        logic.Set<IBattleRepo>(repo);
        var shakes = new List<float>();
        using var binding = logic.Bind();
        binding.OnOutput((in BattleEffectsLogic.Output.ScreenShake o) => shakes.Add(o.Strength));
        logic.Start<BattleEffectsState.Active>();

        repo.NotifyShipHpChanged(495f, 500f);
        repo.NotifyShipHpChanged(480f, 500f);
        repo.NotifyShipHpChanged(490f, 500f);

        shakes.Count.ShouldBe(2);
        shakes[1].ShouldBeGreaterThan(shakes[0]);
        BattleEffectsLogic.ShakeFor(1000f).Strength.ShouldBe(BattleEffectsLogic.SHAKE_MAX);
        BattleEffectsLogic.ShakeFor(0.1f).Strength.ShouldBe(BattleEffectsLogic.SHAKE_MIN);
        logic.Dispose();
    }

    [Test]
    public void HitSoundIsThrottled()
    {
        using var repo = new BattleRepo();
        var (logic, sounds, _) = Create(repo);

        for (int i = 0; i < 5; i++)
        {
            repo.ReduceEnemyDurability(100f, 10f, 0f, 0f);
        }
        sounds.FindAll(s => s == SoundKind.Hit).Count.ShouldBe(1);

        logic.Input(new BattleEffectsLogic.Input.Tick(0.07));
        repo.ReduceEnemyDurability(100f, 10f, 0f, 0f);
        sounds.FindAll(s => s == SoundKind.Hit).Count.ShouldBe(2);
        logic.Dispose();
    }

    [Test]
    public void ExplosionSizeFollowsRadiusWithinLimits()
    {
        BattleEffectsLogic.ExplosionSize(BattleEffectsLogic.EXPLOSION_BASE_RADIUS).ShouldBe(1f, 0.0001f);
        BattleEffectsLogic.ExplosionSize(230f).ShouldBeGreaterThan(BattleEffectsLogic.ExplosionSize(60f));
        BattleEffectsLogic.ExplosionSize(1f).ShouldBe(0.5f);
        BattleEffectsLogic.ExplosionSize(10000f).ShouldBe(4f);
    }
}
