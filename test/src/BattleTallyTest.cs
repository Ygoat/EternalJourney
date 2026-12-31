namespace EternalJourney.Battle.Domain;

using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Status;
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
        tally.Damaged(DamageKind.Laser, new WeaponSource(WeaponType.Laser, 0), remaining: 100f, damage: 30f, boost: 1f);
        // 倒しきった後の余りは数えない
        tally.Damaged(DamageKind.Laser, new WeaponSource(WeaponType.Laser, 0), remaining: 20f, damage: 500f, boost: 1f);
        tally.Damaged(new StatusDamage(5f, Element: StatusElement.Corrosion), remaining: 100f, damage: 5f);

        DamageReport report = tally.Report();
        report.Shares[0].Damage.ShouldBe(50f);
        report.Shares[1].Damage.ShouldBe(5f);
        report.Shares[0].Name.ShouldBe("レーザー");
        report.Shares[0].IsWeapon.ShouldBeTrue();
        report.Shares[1].Name.ShouldBe("腐食");
        report.Shares[1].IsWeapon.ShouldBeFalse();
        report.ReactionDamage.ShouldBe(0f);
    }

    /// <summary>
    /// 粉砕の上乗せは、なければ与えられなかった分だけ
    /// </summary>
    [Test]
    public void ShatterDamageIsOnlyTheExtraPart()
    {
        var tally = new BattleTally();
        tally.ReactionTriggered(StatusReaction.Shatter);
        tally.Damaged(DamageKind.Explosion, new WeaponSource(WeaponType.Explosion, 0), remaining: 100f, damage: 60f, boost: 3f);
        tally.Report().ReactionDamage.ShouldBe(40f, 0.001f);
        tally.Report().ReactionCount.ShouldBe(1);

        // 粉砕がなくても倒せていたなら、上乗せは 0
        tally.Damaged(DamageKind.Explosion, new WeaponSource(WeaponType.Explosion, 0), remaining: 10f, damage: 60f, boost: 3f);
        tally.Report().ReactionDamage.ShouldBe(40f, 0.001f);
    }

    /// <summary>
    /// 掛け合わせそのもののダメージは丸ごと数え、名前ごとの行にする
    /// </summary>
    [Test]
    public void ReactionDamageHasItsOwnRow()
    {
        var tally = new BattleTally();
        var shock = new StatusDamage(60f, Reaction: StatusReaction.ThermalShock);
        tally.Damaged(shock, remaining: 100f, damage: 60f);
        tally.Damaged(shock, remaining: 40f, damage: 60f);

        DamageReport report = tally.Report();
        report.ReactionDamage.ShouldBe(100f, 0.001f);
        report.Shares.ShouldHaveSingleItem().ShouldBe(new DamageShare("熱衝撃", report.Shares[0].IconPath, 100f, IsWeapon: false));
    }

    /// <summary>
    /// 腐食・燃焼のダメージは、掛け合わせで増えた分だけを数える
    /// </summary>
    [Test]
    public void ElementDamageCountsOnlyTheBoostedPart()
    {
        var tally = new BattleTally();
        var burn = new StatusDamage(30f, Element: StatusElement.Burn, Boost: 3f);
        tally.Damaged(burn, remaining: 100f, damage: 30f, boost: 3f);
        tally.Report().ReactionDamage.ShouldBe(20f, 0.001f);
        tally.Damaged(burn with { Boost = 1f }, remaining: 100f, damage: 10f);
        tally.Report().ReactionDamage.ShouldBe(20f, 0.001f);
    }
}
