namespace EternalJourney.Cores.Models.Weapon;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Weapon.Continuous;
using EternalJourney.Weapon.Standard;
using EternalJourney.WeaponTrait;
using Godot;
using Shouldly;

public class WeaponCatalogTest : TestClass
{
    public WeaponCatalogTest(Node testScene) : base(testScene) { }

    [Test]
    public void ThirtyWeaponsWithDistinctNamesAndPrices()
    {
        WeaponCatalog.All.Count.ShouldBe(30);
        WeaponCatalog.All.Select(w => w.Name).Distinct().Count().ShouldBe(30);
        WeaponCatalog.All.Select(w => w.ScenePath).Distinct().Count().ShouldBe(30);
        Enum.GetValues<WeaponType>().ShouldAllBe(t => WeaponCatalog.Get(t).Type == t);
        // 最初から使える武器だけが無料
        WeaponCatalog.All.Where(w => ProgressCatalog.Find(ProgressCatalog.IdOf(w.Type))!.UnlockPrice == 0).Select(w => w.Type)
            .ShouldBe(new[] { WeaponType.Normal, WeaponType.Laser, WeaponType.Flame }, ignoreOrder: true);
    }

    /// <summary>
    /// カタログの分類・特性・働きが、シーンの設定とずれていないか
    /// </summary>
    [Test]
    public void CatalogMatchesScenes()
    {
        foreach (WeaponDefinition def in WeaponCatalog.All)
        {
            Node weapon = GD.Load<PackedScene>(def.ScenePath).Instantiate();
            (WeaponKind kind, WeaponTraitConfig? trait, bool poison, bool stun) = weapon switch
            {
                ContinuousWeapon c => (c.Kind, c.TraitConfig, c.PoisonEnabled, c.StunEnabled),
                StandardWeapon s => (s.Kind, s.TraitConfig, Bullet(s, "PoisonEnabled"), Bullet(s, "StunEnabled")),
                _ => throw new InvalidOperationException(def.Name),
            };
            kind.ShouldBe(def.Kind, def.Name);
            (trait?.Type ?? WeaponTraitType.None).ShouldBe(def.TraitType, def.Name);
            poison.ShouldBe(def.Has(WeaponEffect.Poison), def.Name);
            stun.ShouldBe(def.Has(WeaponEffect.Stun), def.Name);
            weapon.Free();
        }
    }

    private static bool Bullet(StandardWeapon weapon, string property)
    {
        Node bullet = weapon.GetNode("StandardBulletFactory").Get("BulletScene").As<PackedScene>().Instantiate();
        bool value = bullet.Get(property).AsBool();
        bullet.Free();
        return value;
    }
}
