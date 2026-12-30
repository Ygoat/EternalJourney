namespace EternalJourney.Cores.Models.Weapon;

using Chickensoft.GoDotTest;
using EternalJourney.Bullet.Standard;
using EternalJourney.Weapon.Continuous;
using EternalJourney.Weapon.Standard;
using EternalJourney.WeaponTrait;
using Godot;
using Shouldly;

/// <summary>
/// タイトルに出す武器の性能が、実際のシーンの値とずれていないか
/// </summary>
public class WeaponSpecTest : TestClass
{
    public WeaponSpecTest(Node testScene) : base(testScene) { }

    [Test]
    public void SpecMatchesScenes()
    {
        foreach (WeaponDefinition def in WeaponCatalog.All)
        {
            Node weapon = GD.Load<PackedScene>(def.ScenePath).Instantiate();
            WeaponSpec actual = weapon switch
            {
                ContinuousWeapon continuous => new WeaponSpec(continuous.Atk, continuous.DamageInterval),
                StandardWeapon standard => Read(standard),
                _ => throw new System.InvalidOperationException(def.Name),
            };
            def.Spec.Damage.ShouldBe(actual.Damage, 0.001f, def.Name);
            def.Spec.Interval.ShouldBe(actual.Interval, 0.001f, def.Name);
            def.Spec.Pellets.ShouldBe(actual.Pellets, def.Name);
            def.Spec.IsCharge.ShouldBe(actual.IsCharge, def.Name);
            weapon.Free();
        }
    }

    private static WeaponSpec Read(StandardWeapon weapon)
    {
        Node factory = weapon.GetNode("StandardBulletFactory");
        var bullet = factory.Get("BulletScene").As<PackedScene>().Instantiate<StandardBullet>();
        bullet.Status.ShouldNotBeNull($"{weapon.Name}: {bullet.SceneFilePath}");
        float damage = bullet.Status.Atk;
        bullet.Free();
        if (weapon.TraitConfig is { Type: WeaponTraitType.Charge } charge)
        {
            return new WeaponSpec(damage * charge.DamageMultiplier, charge.LockTime, weapon.PelletCount, IsCharge: true);
        }
        float interval = weapon.Status.Spd > 0f ? weapon.Status.Spd : (float)factory.Get("WaitTime");
        return new WeaponSpec(damage, interval, weapon.PelletCount);
    }
}
