namespace EternalJourney.BattleEffects.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Audio;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Weapon;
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

        // 研究の始まりの音は、研究画面がファンファーレを鳴らす
        repo.AddScrap(BattleRepo.INITIAL_RESEARCH_COST);
        repo.TryStartResearch();
        repo.NotifyGameOver();

        sounds.ShouldBe(new[] { SoundKind.GameOver });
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

        repo.NotifyBossWarning(BossKind.Flagship);
        appRepo.Bgm.Value.ShouldBe(BgmTrack.Boss);
        repo.NotifyBossDefeated();
        appRepo.Bgm.Value.ShouldBe(BgmTrack.Battle);
        repo.BossDefeatedCount.ShouldBe(1);
        logic.Dispose();
    }

    [Test]
    public void ShotSoundIsThrottledPerWeaponType()
    {
        using var repo = new BattleRepo();
        var (logic, _, _) = Create(repo);
        var shots = new List<SoundCue>();
        using var binding = logic.Bind();
        binding.OnOutput((in BattleEffectsLogic.Output.PlayWeaponSound o) => shots.Add(o.Cue));

        // 同じ種類は間引くが、違う種類の武器の音は消さない
        repo.NotifyPlayerWeaponFired(WeaponType.Normal);
        repo.NotifyPlayerWeaponFired(WeaponType.Normal);
        repo.NotifyPlayerWeaponFired(WeaponType.Scatter);
        shots.ShouldBe(new[] { WeaponSoundCatalog.Shot(WeaponType.Normal), WeaponSoundCatalog.Shot(WeaponType.Scatter) });

        logic.Input(new BattleEffectsLogic.Input.Tick(0.15));
        repo.NotifyPlayerWeaponFired(WeaponType.Normal);
        shots.Count.ShouldBe(3);
        logic.Dispose();
    }

    [Test]
    public void RapidFireIsNotThinnedOut()
    {
        using var repo = new BattleRepo();
        var (logic, _, _) = Create(repo);
        int shots = 0;
        using var binding = logic.Bind();
        binding.OnOutput((in BattleEffectsLogic.Output.PlayWeaponSound _) => shots++);

        // 通常弾の連射（60fps で 5 フレームごと＝約 0.083 秒）は、1発ごとに鳴って「ババババ」とつながる
        for (int frame = 0; frame < 60; frame++)
        {
            if (frame % 5 == 0)
            {
                repo.NotifyPlayerWeaponFired(WeaponType.Normal);
            }
            logic.Input(new BattleEffectsLogic.Input.Tick(1.0 / 60.0));
        }
        shots.ShouldBe(12);
        logic.Dispose();
    }

    private static (BattleEffectsLogic logic, List<string> log) CreateBeamLog(BattleRepo repo)
    {
        var logic = new BattleEffectsLogic();
        logic.Set<IBattleRepo>(repo);
        var log = new List<string>();
        logic.Bind()
            .OnOutput((in BattleEffectsLogic.Output.PlayWeaponSound _) => log.Add("start"))
            .OnOutput((in BattleEffectsLogic.Output.StartBeamSound o) => log.Add($"on {o.Type}"))
            .OnOutput((in BattleEffectsLogic.Output.StopBeamSound o) => log.Add($"off {o.Type}"))
            .OnOutput((in BattleEffectsLogic.Output.StopAllBeamSounds _) => log.Add("off all"));
        logic.Start<BattleEffectsState.Active>();
        return (logic, log);
    }

    [Test]
    public void BeamSoundLastsWhileAnyWeaponOfTheTypeIsFiring()
    {
        using var repo = new BattleRepo();
        var (logic, log) = CreateBeamLog(repo);

        // 武器は待機に入るたびに「止めた」と伝えてくる。照射していない武器の分は何もしない
        repo.NotifyPlayerBeamChanged(0, WeaponType.Laser, false);
        log.ShouldBeEmpty();

        repo.NotifyPlayerBeamChanged(0, WeaponType.Laser, true);
        repo.NotifyPlayerBeamChanged(1, WeaponType.Laser, true);
        repo.NotifyPlayerBeamChanged(2, WeaponType.Flame, true);
        repo.NotifyPlayerBeamChanged(0, WeaponType.Laser, false);
        string.Join(",", log).ShouldBe("start,on Laser,start,on Flame");

        repo.NotifyPlayerBeamChanged(1, WeaponType.Laser, false);
        log[^1].ShouldBe("off Laser");
        logic.Dispose();
    }

    [Test]
    public void BeamStartSoundIsNotRepeatedWhenTheBeamFlickers()
    {
        using var repo = new BattleRepo();
        var (logic, log) = CreateBeamLog(repo);

        for (int i = 0; i < 3; i++)
        {
            repo.NotifyPlayerBeamChanged(0, WeaponType.Cold, true);
            repo.NotifyPlayerBeamChanged(0, WeaponType.Cold, false);
        }
        log.FindAll(s => s == "start").Count.ShouldBe(1);
        log.FindAll(s => s == "on Cold").Count.ShouldBe(3);
        log.FindAll(s => s == "off Cold").Count.ShouldBe(3);

        logic.Input(new BattleEffectsLogic.Input.Tick(0.5));
        repo.NotifyPlayerBeamChanged(0, WeaponType.Cold, true);
        log.FindAll(s => s == "start").Count.ShouldBe(2);
        logic.Dispose();
    }

    [Test]
    public void GameOverStopsAllBeamSounds()
    {
        using var repo = new BattleRepo();
        var (logic, log) = CreateBeamLog(repo);

        repo.NotifyPlayerBeamChanged(0, WeaponType.Laser, true);
        repo.NotifyGameOver();
        log[^1].ShouldBe("off all");
        logic.Dispose();
    }

    [Test]
    public void HitSoundDependsOnDamageKind()
    {
        BattleEffectsLogic.HitSoundFor(DamageKind.Bullet).ShouldBe(SoundKind.Hit);
        BattleEffectsLogic.HitSoundFor(DamageKind.Explosion).ShouldBe(SoundKind.Hit);
        BattleEffectsLogic.HitSoundFor(DamageKind.Laser).ShouldBe(SoundKind.Sizzle);
        BattleEffectsLogic.HitSoundFor(DamageKind.Spray).ShouldBe(SoundKind.Sizzle);
        BattleEffectsLogic.HitSoundFor(DamageKind.Status).ShouldBeNull();

        using var repo = new BattleRepo();
        var (logic, sounds, _) = Create(repo);
        repo.ReduceEnemyDurability(100f, 10f, 0f, 0f, DamageKind.Laser);
        repo.ReduceEnemyDurability(100f, 10f, 0f, 0f, DamageKind.Status);
        sounds.ShouldBe(new[] { SoundKind.Sizzle });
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

        logic.Input(new BattleEffectsLogic.Input.Tick(0.08));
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

    [Test]
    public void SinkingShipKeepsBurstingAndStaysQuietOtherwise()
    {
        using var repo = new BattleRepo();
        using var appRepo = new AppRepo();
        var (logic, sounds, effects) = Create(repo);
        logic.Set<IAppRepo>(appRepo);
        appRepo.PlayBgm(BgmTrack.Battle);
        repo.SinkShip();
        appRepo.Bgm.Value.ShouldBe(BgmTrack.None);
        logic.State.ShouldBeOfType<BattleEffectsState.Sinking>();
        sounds.ShouldBe(new[] { SoundKind.GameOver });
        int before = effects.FindAll(kind => kind == EffectKind.HullBurst).Count;
        for (int i = 0; i < 10; i++)
        {
            logic.Input(new BattleEffectsLogic.Input.Tick(BattleEffectsLogic.HULL_BURST_INTERVAL));
        }
        effects.FindAll(kind => kind == EffectKind.HullBurst).Count.ShouldBeInRange(before + 9, before + 11);
        repo.NotifyShipHpChanged(0f, 100f);
        repo.NotifyGameOver();
        sounds.FindAll(kind => kind == SoundKind.GameOver).Count.ShouldBe(1);
        sounds.ShouldNotContain(SoundKind.Damaged);
        logic.Dispose();
    }
}
