namespace EternalJourney.Cores.Models.Enemy;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class EnemyWaveTest : TestClass
{
    public EnemyWaveTest(Node testScene) : base(testScene) { }

    [Test]
    public void LevelRisesWithTimeAndIsCapped()
    {
        EnemyWave.LevelAt(0f).ShouldBe(0);
        EnemyWave.LevelAt(EnemyWave.LEVEL_DURATION - 0.1f).ShouldBe(0);
        EnemyWave.LevelAt(EnemyWave.LEVEL_DURATION).ShouldBe(1);
        EnemyWave.LevelAt(99999f).ShouldBe(EnemyWave.MAX_LEVEL);
        EnemyWave.SpGainMultiplier(0).ShouldBe(1f);
    }

    [Test]
    public void EnemyKindsUnlockInOrder()
    {
        EnemyWave.Unlocked(0).ShouldBe(new[] { EnemyKind.Normal });
        EnemyWave.Unlocked(2).ShouldBe(new[] { EnemyKind.Normal, EnemyKind.SineWave, EnemyKind.StopAndGo, EnemyKind.Swarm });
        // 分裂体だけは、分裂機を倒したときにしか出ない
        EnemyWave.Unlocked(EnemyWave.MAX_LEVEL).ShouldBe(Enum.GetValues<EnemyKind>().Where(kind => kind != EnemyKind.Fragment));
    }

    [Test]
    public void EnemiesGetMoreFrequentAndStronger()
    {
        for (int level = 1; level <= EnemyWave.MAX_LEVEL; level++)
        {
            if (level <= EnemyWave.ENDLESS_LEVEL)
            {
                EnemyWave.SpawnInterval(level).ShouldBeLessThan(EnemyWave.SpawnInterval(level - 1));
            }
            else
            {
                // 終盤は数を増やさず、硬さと攻撃力だけを上げる（同時に出る敵と弾の数を抑える）
                EnemyWave.SpawnInterval(level).ShouldBe(EnemyWave.SpawnInterval(level - 1));
            }
            EnemyWave.HpMultiplier(level).ShouldBeGreaterThan(EnemyWave.HpMultiplier(level - 1));
            EnemyWave.AtkMultiplier(level).ShouldBeGreaterThan(EnemyWave.AtkMultiplier(level - 1));
            // 敵が増えるぶん、SP は溜まりにくくなる
            EnemyWave.SpGainMultiplier(level).ShouldBeLessThan(EnemyWave.SpGainMultiplier(level - 1));
        }
    }

    [Test]
    public void TwinGunsAppearOnlyAfterLevelThree()
    {
        var random = new Random(3);
        Enumerable.Range(0, 200).Select(_ => EnemyWave.RollBuff(2, random).GunCount).ShouldAllBe(c => c == 1);
        int twins = Enumerable.Range(0, 400).Count(_ => EnemyWave.RollBuff(12, random).GunCount == 2);
        twins.ShouldBeGreaterThan(200);
        twins.ShouldBeLessThan(400);
    }

    [Test]
    public void LaterBossesAreTougherAndUseAllGuns()
    {
        EnemyBuff first = EnemyWave.BossBuff(0, 2);
        EnemyBuff second = EnemyWave.BossBuff(1, 2);
        second.HpMultiplier.ShouldBeGreaterThan(first.HpMultiplier);
        first.GunCount.ShouldBe(EnemyBuff.ALL_GUNS);
    }

    [Test]
    public void PickedKindsAreAlwaysUnlockedAndGroupsHaveFormations()
    {
        var random = new Random(8);
        for (int level = 0; level <= EnemyWave.MAX_LEVEL; level++)
        {
            for (int i = 0; i < 50; i++)
            {
                EnemyWave.UnlockLevel(EnemyWave.PickKind(level, random)).ShouldBeLessThanOrEqualTo(level);
            }
        }
        EnemyWave.FormationOffsets(EnemyKind.Swarm).Count.ShouldBe(EnemyWave.GroupSize(EnemyKind.Swarm));
        EnemyWave.FormationOffsets(EnemyKind.Swarm).Distinct().Count().ShouldBe(EnemyWave.GroupSize(EnemyKind.Swarm));
        EnemyWave.FormationOffsets(EnemyKind.Column).Count.ShouldBe(EnemyWave.GroupSize(EnemyKind.Column));
        EnemyWave.FormationOffsets(EnemyKind.Normal).Count.ShouldBe(1);
    }

    [Test]
    public void OnlySplittersSplit()
    {
        foreach (EnemyKind kind in Enum.GetValues<EnemyKind>())
        {
            (EnemyWave.SplitOf(kind) != null).ShouldBe(kind == EnemyKind.Splitter);
        }
        EnemyWave.SplitOf(null).ShouldBeNull();
        EnemyWave.SplitOf(EnemyKind.Splitter).ShouldBe((EnemyKind.Fragment, EnemyWave.SPLIT_COUNT));
        EnemyWave.SplitOffsets(EnemyWave.SPLIT_COUNT).Distinct().Count().ShouldBe(EnemyWave.SPLIT_COUNT);
        EnemyWave.AppearLevel(EnemyKind.Fragment).ShouldBe(EnemyWave.UnlockLevel(EnemyKind.Splitter));
    }

    [Test]
    public void SmallEnemiesComeInCrowdsFromCrowdLevelWithTheSameTotalHp()
    {
        EnemyWave.GroupSize(EnemyKind.Normal, EnemyWave.CROWD_LEVEL - 1).ShouldBe(1);
        EnemyWave.GroupSize(EnemyKind.Normal, EnemyWave.CROWD_LEVEL).ShouldBeGreaterThan(1);
        EnemyWave.GroupSize(EnemyKind.Normal, 60).ShouldBe(EnemyWave.CROWD_MAX);
        EnemyWave.GroupSize(EnemyKind.Swarm, 60).ShouldBe(EnemyWave.SWARM_MAX);
        EnemyWave.GroupSize(EnemyKind.Heavy, 60).ShouldBe(1);

        foreach (EnemyKind kind in Enum.GetValues<EnemyKind>())
        {
            for (int level = 0; level < 20; level++)
            {
                int count = EnemyWave.GroupSize(kind, level);
                var offsets = EnemyWave.FormationOffsets(kind, level);
                offsets.Count.ShouldBe(count);
                EnemyWave.RollBuff(kind, level, new Random(level)).LeaderOnly.ShouldBe(count > 1 && EnemyWave.GroupSize(kind) == 1);
                (count * EnemyWave.CrowdHpMultiplier(kind, level)).ShouldBe(EnemyWave.GroupSize(kind), 0.001f);
                if (kind != EnemyKind.Column)
                {
                    // 重ならない
                    offsets.Distinct().Count().ShouldBe(count);
                }
            }
        }
    }
}
