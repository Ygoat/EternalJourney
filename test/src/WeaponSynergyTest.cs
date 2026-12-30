namespace EternalJourney.Cores.Models.Weapon;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class WeaponSynergyTest : TestClass
{
    public WeaponSynergyTest(Node testScene) : base(testScene) { }

    [Test]
    public void SynergyDependsOnDamageKindAndStatus()
    {
        WeaponSynergy.OnHit(DamageKind.Explosion, stunned: true, poisoned: false).ShouldBe(SynergyType.Shatter);
        WeaponSynergy.OnHit(DamageKind.Laser, stunned: false, poisoned: true).ShouldBe(SynergyType.Overheat);
        WeaponSynergy.OnHit(DamageKind.Explosion, stunned: false, poisoned: true).ShouldBeNull();
        WeaponSynergy.OnHit(DamageKind.Laser, stunned: true, poisoned: false).ShouldBeNull();
        WeaponSynergy.OnHit(DamageKind.ChainBlast, stunned: true, poisoned: false).ShouldBeNull();
        WeaponSynergy.OnHit(DamageKind.Bullet, stunned: true, poisoned: true).ShouldBeNull();
    }

    [Test]
    public void BossesTakeLessFromSynergies()
    {
        WeaponSynergy.DamageMultiplier(SynergyType.Shatter, isBoss: false).ShouldBe(3f);
        WeaponSynergy.DamageMultiplier(SynergyType.Shatter, isBoss: true).ShouldBe(1.8f);
        WeaponSynergy.DamageMultiplier(SynergyType.Overheat, isBoss: true).ShouldBe(2.5f);
        WeaponSynergy.DamageMultiplier(SynergyType.Overheat, isBoss: false).ShouldBe(4f);
        WeaponSynergy.DamageMultiplier(null, isBoss: false).ShouldBe(1f);
        WeaponSynergy.BlastRadius(80f, poisoned: true).ShouldBe(120f);
        WeaponSynergy.BlastRadius(80f, poisoned: false).ShouldBe(80f);
    }

    [Test]
    public void PartnersAreDescribed()
    {
        WeaponSynergy.PartnerText(WeaponType.Cold).ShouldBe("相性: 爆発弾・ミサイル・多連装ミサイルなど（粉砕 ×3＋破裂）");
        WeaponSynergy.PartnerText(WeaponType.Flame).ShouldContain("レーザー・貫通レーザー・凍結レーザーなど（過熱 ×4＋破裂）");
        WeaponSynergy.PartnerText(WeaponType.Explosion).ShouldBe("相性: 貫通弾・冷凍弾・凍結レーザーなど（粉砕 ×3＋破裂）");
        WeaponSynergy.PartnerText(WeaponType.Laser).ShouldBe("相性: 通常弾・拡散弾・ウイルス弾など（過熱 ×4＋破裂）");
        WeaponSynergy.PartnerText(WeaponType.Gatling).ShouldBe("");
    }

    /// <summary>
    /// 積んだ武器で起こせる相乗効果と、次に積むと起きるもの
    /// </summary>
    [Test]
    public void FormedAndPartnersFollowTheMountedWeapons()
    {
        WeaponSynergy.Formed(new[] { WeaponType.Gatling, WeaponType.Gatling }).ShouldBeEmpty();
        WeaponSynergy.Formed(new[] { WeaponType.Cold, WeaponType.Explosion }).ShouldBe(new[] { SynergyType.Shatter });
        WeaponSynergy.Formed(new[] { WeaponType.Flame, WeaponType.Laser }).ShouldBe(new[] { SynergyType.Overheat, SynergyType.Ignite });

        WeaponSynergy.PartnerOf(new[] { WeaponType.Cold }, WeaponCatalog.Get(WeaponType.Explosion)).ShouldBe(SynergyType.Shatter);
        WeaponSynergy.PartnerOf(new[] { WeaponType.Laser }, WeaponCatalog.Get(WeaponType.Flame)).ShouldBe(SynergyType.Overheat);
        WeaponSynergy.PartnerOf(new[] { WeaponType.Gatling }, WeaponCatalog.Get(WeaponType.Flame)).ShouldBeNull();
        WeaponSynergy.PartnerOf(System.Array.Empty<WeaponType>(), WeaponCatalog.Get(WeaponType.Flame)).ShouldBeNull();
        WeaponSynergy.TagText(SynergyType.Overheat).ShouldBe("過熱 レーザー ×4＋破裂");
    }
}
