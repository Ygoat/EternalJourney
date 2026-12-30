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
    public void BossesTakeLessFromShatter()
    {
        WeaponSynergy.DamageMultiplier(SynergyType.Shatter, isBoss: false).ShouldBe(2f);
        WeaponSynergy.DamageMultiplier(SynergyType.Shatter, isBoss: true).ShouldBe(1.3f);
        WeaponSynergy.DamageMultiplier(SynergyType.Overheat, isBoss: true).ShouldBe(1.5f);
        WeaponSynergy.DamageMultiplier(null, isBoss: false).ShouldBe(1f);
        WeaponSynergy.BlastRadius(80f, poisoned: true).ShouldBe(120f);
        WeaponSynergy.BlastRadius(80f, poisoned: false).ShouldBe(80f);
    }

    [Test]
    public void PartnersAreDescribed()
    {
        WeaponSynergy.PartnerText(WeaponType.Cold).ShouldBe("相性: 爆発弾・ミサイル・多連装ミサイルなど（粉砕）");
        WeaponSynergy.PartnerText(WeaponType.Flame).ShouldContain("レーザー・貫通レーザー・凍結レーザーなど（過熱）");
        WeaponSynergy.PartnerText(WeaponType.Explosion).ShouldBe("相性: 貫通弾・冷凍弾・凍結レーザーなど（粉砕）");
        WeaponSynergy.PartnerText(WeaponType.Laser).ShouldBe("相性: 通常弾・拡散弾・ウイルス弾など（過熱）");
        WeaponSynergy.PartnerText(WeaponType.Gatling).ShouldBe("");
    }
}
