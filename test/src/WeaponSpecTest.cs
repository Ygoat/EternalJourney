namespace EternalJourney.Cores.Models.Weapon;

using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Bullet.Standard;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Ui;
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
            CheckReload(def, weapon.Get("TraitConfig").As<WeaponTraitConfig?>());
            weapon.Free();
        }
    }

    /// <summary>
    /// リロードの表示が、シーンの設定と合っているか
    /// </summary>
    private static void CheckReload(WeaponDefinition def, WeaponTraitConfig? config)
    {
        (config?.Type ?? WeaponTraitType.None).ShouldBe(def.TraitType, def.Name);
        (int magazine, float rest) = config?.Type switch
        {
            WeaponTraitType.Reload => ((int)(config.Capacity / config.CostPerShot), config.LockTime),
            WeaponTraitType.Overheat => (0, config.LockTime),
            WeaponTraitType.Battery => (0, config.Capacity / config.RecoverRate),
            _ => (0, 0f),
        };
        def.Spec.Magazine.ShouldBe(magazine, def.Name);
        def.Spec.Rest.ShouldBe(rest, 0.01f, def.Name);
    }

    /// <summary>
    /// 選択画面の短い言葉が、武器の働きとずれていないか
    /// </summary>
    [Test]
    public void SelectionShowsShotEffectAndReload()
    {
        foreach (WeaponDefinition def in WeaponCatalog.All)
        {
            InfoEntry info = EquipmentInfo.Weapon(def, "", 0);
            info.Body.ShouldBeEmpty(def.Name);
            info.Stats.Select(stat => stat.Label).ShouldBe(new[] { "威力", def.Spec.IsCharge ? "溜め" : "間隔", "射撃", "効果", "リロード" });
            info.Stats.ShouldAllBe(stat => stat.Value.Length > 0 && stat.Value.Length <= 14);
            if (def.Element is StatusElement element)
            {
                def.EffectText.ShouldStartWith(StatusElements.NameOf(element));
            }
            if (def.Has(WeaponEffect.Homing))
            {
                def.Shot.ShouldContain("追尾");
            }
            if (def.Has(WeaponEffect.Leech))
            {
                def.EffectText.ShouldContain("回復");
            }
        }
        WeaponCatalog.Get(WeaponType.Penetrate).EffectText.ShouldBe("破甲・貫通");
        WeaponCatalog.Get(WeaponType.Gatling).EffectText.ShouldBe("なし");
        WeaponCatalog.Get(WeaponType.Normal).ReloadText.ShouldBe("弾倉48発/2秒");
        WeaponCatalog.Get(WeaponType.Penetrate).ReloadText.ShouldBe("不要");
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
