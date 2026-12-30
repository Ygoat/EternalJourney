namespace EternalJourney.Battle.Domain;

using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

public class BattleTallyTest : TestClass
{
    public BattleTallyTest(Node testScene) : base(testScene) { }

    [Test]
    public void DamageIsCountedPerWeaponWithoutOverkill()
    {
        var tally = new BattleTally();
        tally.Damaged(DamageKind.Laser, WeaponType.Laser, remaining: 100f, damage: 30f, synergyRate: 1f);
        // 倒しきった後の余りは数えない
        tally.Damaged(DamageKind.Laser, WeaponType.Laser, remaining: 20f, damage: 500f, synergyRate: 1f);
        tally.Damaged(DamageKind.Poison, null, remaining: 100f, damage: 5f, synergyRate: 1f);

        DamageReport report = tally.Report();
        report.Shares[0].Damage.ShouldBe(50f);
        report.Shares[1].Damage.ShouldBe(5f);
        report.Shares[0].Name.ShouldBe("レーザー");
        report.Shares[0].IsWeapon.ShouldBeTrue();
        report.Shares[1].IsWeapon.ShouldBeFalse();
        report.SynergyDamage.ShouldBe(0f);
    }

    /// <summary>
    /// 相乗効果の上乗せは、なければ与えられなかった分だけ
    /// </summary>
    [Test]
    public void SynergyDamageIsOnlyTheExtraPart()
    {
        var tally = new BattleTally();
        tally.SynergyTriggered(SynergyType.Shatter);
        tally.Damaged(DamageKind.Explosion, WeaponType.Explosion, remaining: 100f, damage: 60f, synergyRate: 3f);
        tally.Report().SynergyDamage.ShouldBe(40f, 0.001f);

        // 相乗効果がなくても倒せていたなら、上乗せは 0
        tally.Damaged(DamageKind.Explosion, WeaponType.Explosion, remaining: 10f, damage: 60f, synergyRate: 3f);
        tally.Report().SynergyDamage.ShouldBe(40f, 0.001f);
        tally.Report().SynergyCount.ShouldBe(1);

        // 破裂の巻き込みは丸ごと上乗せに数え、倒した武器の働きにする
        tally.Damaged(DamageKind.Burst, WeaponType.Explosion, remaining: 100f, damage: 25f, synergyRate: 1f);
        tally.Report().SynergyDamage.ShouldBe(65f, 0.001f);
        tally.Report().Shares[0].Damage.ShouldBe(95f, 0.001f);
    }
}
