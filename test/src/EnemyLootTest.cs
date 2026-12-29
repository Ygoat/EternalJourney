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
