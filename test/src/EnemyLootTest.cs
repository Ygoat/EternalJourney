namespace EternalJourney.Cores.Models.Enemy;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class EnemyLootTest : TestClass
{
    public EnemyLootTest(Node testScene) : base(testScene) { }

    private static float Scrap(Loot loot) => EnemyLoot.Total(PickupKind.Scrap, loot);

    private static float Energy(Loot loot) => EnemyLoot.Total(PickupKind.Energy, loot);

    [Test]
    public void EveryKindDropsBoth()
    {
        foreach (EnemyKind kind in Enum.GetValues<EnemyKind>())
        {
            Loot loot = EnemyLoot.For(kind, isBoss: false);
            Scrap(loot).ShouldBeGreaterThan(0f, kind.ToString());
            Energy(loot).ShouldBeGreaterThan(0f, kind.ToString());
        }
    }

    [Test]
    public void AmountDependsOnTheEnemy()
    {
        Loot swarm = EnemyLoot.For(EnemyKind.Swarm, false);
        Loot heavy = EnemyLoot.For(EnemyKind.Heavy, false);
        Loot part = EnemyLoot.For(null, false);
        Loot boss = EnemyLoot.For(null, true);
        Scrap(heavy).ShouldBe(7f);
        Energy(heavy).ShouldBe(7f);
        Scrap(heavy).ShouldBeGreaterThan(Scrap(swarm));
        Scrap(boss).ShouldBeGreaterThan(Scrap(heavy));
        Energy(part).ShouldBeGreaterThan(Energy(heavy));
        Energy(boss).ShouldBeGreaterThan(Energy(part));
        // 突撃機はエナジーコア、停止機はスクラップに寄せる
        Loot kamikaze = EnemyLoot.For(EnemyKind.Kamikaze, false);
        Loot stopAndGo = EnemyLoot.For(EnemyKind.StopAndGo, false);
        Energy(kamikaze).ShouldBeGreaterThan(Energy(stopAndGo));
        Scrap(stopAndGo).ShouldBeGreaterThan(Scrap(kamikaze));
    }

    /// <summary>
    /// リペアコアは確率で落ち、強い敵ほど出やすく大きい。ボスは必ず落とす
    /// </summary>
    [Test]
    public void RepairCoresDropByChance()
    {
        EnemyLoot.Drops(PickupKind.Repair, EnemyKind.Normal, false, 0f, () => EnemyLoot.REPAIR - 0.001f)
            .Single().Size.ShouldBe(PickupSize.Small);
        EnemyLoot.Drops(PickupKind.Repair, EnemyKind.Normal, false, 0f, () => EnemyLoot.REPAIR).ShouldBeEmpty();
        // 研究やスキルの上乗せで、出やすくなる
        EnemyLoot.Drops(PickupKind.Repair, EnemyKind.Normal, false, 0.15f, () => EnemyLoot.REPAIR + 0.1f).Count.ShouldBe(1);
        EnemyLoot.Drops(PickupKind.Repair, null, true, 0f, () => 0.999).Single().Size.ShouldBe(PickupSize.Large);

        foreach (EnemyKind kind in Enum.GetValues<EnemyKind>())
        {
            EnemyLoot.RepairOf(kind, false).Chance.ShouldBeInRange(EnemyLoot.SWARM_REPAIR, EnemyLoot.HEAVY_REPAIR);
            // ほかの回収物は抽選しない
            EnemyLoot.Drops(PickupKind.Scrap, kind, false, 0f, () => 1.0).ShouldNotBeEmpty();
        }
    }

    [Test]
    public void LargerPiecesAreWorthMore()
    {
        foreach (PickupKind kind in Enum.GetValues<PickupKind>())
        {
            float[] amounts = Enum.GetValues<PickupSize>().Select(size => EnemyLoot.AmountOf(kind, size)).ToArray();
            amounts.ShouldBe(amounts.Order());
            amounts.Distinct().Count().ShouldBe(3);
        }
        var pieces = EnemyLoot.Pieces(PickupKind.Scrap, EnemyLoot.For(EnemyKind.Heavy, false));
        pieces.Count(p => p.Size == PickupSize.Medium).ShouldBe(2);
        pieces.Count(p => p.Size == PickupSize.Small).ShouldBe(1);
        EnemyLoot.Pieces(PickupKind.Scrap, default).ShouldBeEmpty();
    }
}
