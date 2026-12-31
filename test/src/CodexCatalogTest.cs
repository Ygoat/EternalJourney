namespace EternalJourney.Cores.Models.Progress;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using Godot;
using Shouldly;

public class CodexCatalogTest : TestClass
{
    public CodexCatalogTest(Node testScene) : base(testScene) { }

    private static readonly string[] ClearedBosses = { "Boss.Flagship", "Boss.Barrage" };

    private static readonly string[] ClaimedOnce = { "Kills100" };

    [Test]
    public void EveryKindHasItsOwnEntry()
    {
        CodexCatalog.Of(CodexKind.Enemy).Count.ShouldBe(Enum.GetValues<EnemyKind>().Length);
        CodexCatalog.Of(CodexKind.Boss).Count.ShouldBe(Enum.GetValues<BossKind>().Length);
        CodexCatalog.Of(CodexKind.Weapon).Count.ShouldBe(Enum.GetValues<WeaponType>().Length);
        CodexCatalog.Of(CodexKind.Card).Count.ShouldBe(Enum.GetValues<ResearchCardType>().Length);
        CodexCatalog.All.Select(entry => entry.Id).ShouldBeUnique();
        foreach (CodexEntry entry in CodexCatalog.All)
        {
            entry.Name.ShouldNotBeNullOrEmpty(entry.Id);
            entry.Description.ShouldNotBeNullOrEmpty(entry.Id);
            entry.Hint.ShouldNotBeNullOrEmpty(entry.Id);
        }
    }

    [Test]
    public void EnemyScenesKnowTheirKind()
    {
        var scenes = new Dictionary<string, EnemyKind>
        {
            ["01_NormalEnemy"] = EnemyKind.Normal,
            ["02_SineWaveEnemy"] = EnemyKind.SineWave,
            ["03_HomingEnemy"] = EnemyKind.Homing,
            ["04_StopAndGoEnemy"] = EnemyKind.StopAndGo,
            ["05_OrbitEnemy"] = EnemyKind.Orbit,
            ["07_SwarmEnemy"] = EnemyKind.Swarm,
            ["08_KamikazeEnemy"] = EnemyKind.Kamikaze,
            ["09_HeavyEnemy"] = EnemyKind.Heavy,
            ["10_ColumnEnemy"] = EnemyKind.Column,
            ["14_GuardianEnemy"] = EnemyKind.Guardian,
            ["15_SquadEnemy"] = EnemyKind.Squad,
            ["16_SplitterEnemy"] = EnemyKind.Splitter,
            ["17_FragmentEnemy"] = EnemyKind.Fragment,
            ["18_LancerEnemy"] = EnemyKind.Lancer,
            ["19_LeechEnemy"] = EnemyKind.Leech,
            ["28_GatlerEnemy"] = EnemyKind.Gatler,
            ["29_BatteryEnemy"] = EnemyKind.Battery,
            ["30_RunnerEnemy"] = EnemyKind.Runner,
            ["31_SpiralEnemy"] = EnemyKind.Spiral,
            ["32_BulwarkEnemy"] = EnemyKind.Bulwark,
            ["33_RegeneratorEnemy"] = EnemyKind.Regenerator,
        };
        foreach ((string scene, EnemyKind kind) in scenes)
        {
            Node node = GD.Load<PackedScene>($"res://src/enemy/{scene}.tscn").Instantiate();
            ((IBaseEnemy)node).Species.ShouldBe(kind, scene);
            node.Free();
        }
        Node boss = GD.Load<PackedScene>("res://src/enemy/06_BossEnemy.tscn").Instantiate();
        ((IBaseEnemy)boss).Species.ShouldBeNull();
        boss.Free();
    }

    [Test]
    public void BattleRemembersBossesAndCards()
    {
        using var repo = new BattleRepo();
        repo.Findings.ShouldBeEmpty();
        repo.SetStage(StageCatalog.Get(StageId.Nebula));

        repo.NotifyBossWarning(BossKind.Barrage);
        repo.Findings["Boss.Barrage"].ShouldBe(0);
        repo.NotifyBossDefeated();
        repo.Findings["Boss.Barrage"].ShouldBe(1);

        ResearchCardType type = ResearchCardCatalog.All[0].Type;
        repo.ApplyResearchCard(new ResearchCard(type, ResearchRarity.Common));
        repo.ApplyResearchCard(new ResearchCard(type, ResearchRarity.Epic));
        repo.Findings[CodexCatalog.IdOf(type)].ShouldBe(2);
        repo.Findings.Keys.ShouldAllBe(id => CodexCatalog.IsRecordable(id));
    }

    [Test]
    public void DiscoveriesAddUpAndIgnoreUnknownNames()
    {
        ProgressData data = new ProgressData()
            .Discover(new Dictionary<string, int> { ["Enemy.Normal"] = 3, ["Boss.Flagship"] = 0 })
            .Discover(new Dictionary<string, int> { ["Enemy.Normal"] = 4, ["Enemy.Unknown"] = 1 });
        data.Codex["Enemy.Normal"].ShouldBe(7);
        data.Codex["Boss.Flagship"].ShouldBe(0);
        data.Codex.Count.ShouldBe(2);

        data.IsKnown(CodexCatalog.All.First(entry => entry.Id == "Boss.Flagship")).ShouldBeTrue();
        data.IsKnown(CodexCatalog.All.First(entry => entry.Id == "Boss.Citadel")).ShouldBeFalse();
        // 武器は解放の状態だけで決まる
        data.IsKnown(CodexCatalog.All.First(entry => entry.Id == "Weapon.Normal")).ShouldBeTrue();
        data.IsKnown(CodexCatalog.All.First(entry => entry.Id == "Weapon.Scatter")).ShouldBeFalse();
    }

    [Test]
    public void SaveWithoutCodexIsFilledFromClearedStages()
    {
        ProgressData old = (new ProgressData { ClearedStages = new[] { StageId.Asteroid, StageId.Nebula } } with
        {
            Codex = null!,
            Claimed = null!,
        }).Sanitize();
        old.Codex.Keys.ShouldBe(ClearedBosses, ignoreOrder: true);
        old.Claimed.ShouldBeEmpty();

        ProgressData broken = new ProgressData
        {
            Codex = new Dictionary<string, int> { ["Enemy.Normal"] = -5, ["Nope"] = 1, ["Card.OmniShot"] = 2 },
            Claimed = new[] { "Kills100", "Kills100", "Nope" },
        }.Sanitize();
        broken.Codex.ShouldBe(new Dictionary<string, int> { ["Enemy.Normal"] = 0 });
        broken.Claimed.ShouldBe(ClaimedOnce);
    }
}
