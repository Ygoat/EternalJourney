namespace EternalJourney.Cores.Models.Weapon;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Repositories;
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
            (WeaponKind kind, WeaponTraitConfig? trait) = weapon switch
            {
                ContinuousWeapon c => (c.Kind, c.TraitConfig),
                StandardWeapon s => (s.Kind, s.TraitConfig),
                _ => throw new InvalidOperationException(def.Name),
            };
            kind.ShouldBe(def.Kind, def.Name);
            (trait?.Type ?? WeaponTraitType.None).ShouldBe(def.TraitType, def.Name);
            weapon.Free();
        }
    }

    /// <summary>
    /// 属性のある武器にだけ、状態異常の数値の設定がある
    /// </summary>
    [Test]
    public void EveryElementalWeaponHasItsStatusNumbers()
    {
        StatusConfig config = StatusConfigReader.Load();
        config.Weapons.Keys.ShouldBe(WeaponCatalog.All.Where(def => def.Element != null).Select(def => def.Type), ignoreOrder: true);
        config.Weapons.Values.ShouldAllBe(weapon => weapon.Gain > 0f && weapon.Power > 0f);
        // どの属性も、起こせる武器が1つ以上ある
        Enum.GetValues<StatusElement>().ShouldAllBe(element => WeaponCatalog.All.Any(def => def.Element == element));
    }
}
