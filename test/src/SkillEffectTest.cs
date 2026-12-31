namespace EternalJourney.Battle.Domain;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using Godot;
using Shouldly;

/// <summary>
/// スキルの効果が、ダメージ・状態異常・船にどう効くか
/// </summary>
public class SkillEffectTest : TestClass
{
    public SkillEffectTest(Node testScene) : base(testScene) { }

    private static readonly WeaponSource Laser = new(WeaponType.Laser, 0);

    private static readonly WeaponSource Toxic = new(WeaponType.Toxic, 1);

    private BattleRepo _repo = default!;
    private BaseEnemy _enemy = default!;
    private BaseEnemy _near = default!;

    [Setup]
    public void Setup()
    {
        _repo = new BattleRepo { Roll = () => 0.99 };
        _enemy = new BaseEnemy { Status = new EternalJourney.Common.Traits.Status { MaxDur = 1000f, CurrentDur = 1000f } };
        _near = new BaseEnemy { Status = new EternalJourney.Common.Traits.Status { MaxDur = 1000f, CurrentDur = 1000f } };
        _repo.Status.Register(_enemy.StatusHost, EnemyKind.Normal);
        _repo.Status.Register(_near.StatusHost, EnemyKind.Normal);
    }

    [Cleanup]
    public void Cleanup()
    {
        _enemy.Free();
        _near.Free();
        _repo.Dispose();
    }

    private void Use(SkillType type) => _repo.SetBuff("test", SkillCatalog.Get(type).Buff);

    /// <summary>
    /// 1回当てて、与えたダメージを返す
    /// </summary>
    private float Damage(DamageKind kind, WeaponSource? source, float atk = 10f) => 1000f - _repo.HitEnemy(_enemy, atk, kind, source);

    private int LevelOf(BaseEnemy enemy, StatusElement element) => _repo.Status.Of(enemy.StatusHost)!.LevelOf(element);

    [Test]
    public void PowerShotHelpsEverythingButTurretPowerOnlyTurrets()
    {
        float turret = Damage(DamageKind.Laser, Laser);
        float assist = Damage(DamageKind.Skill, null);
        Use(SkillType.PowerShot);
        Damage(DamageKind.Laser, Laser).ShouldBe(turret * 1.5f, 0.01f);
        Damage(DamageKind.Skill, null).ShouldBe(assist * 1.5f, 0.01f);
        Use(SkillType.Barricade);
        Damage(DamageKind.Laser, Laser).ShouldBe(turret * 1.25f, 0.01f);
        Damage(DamageKind.Skill, null).ShouldBe(assist, 0.01f);
        // 僚機の武器にも乗らない
        Damage(DamageKind.Laser, Laser with { BySkill = true }).ShouldBe(turret, 0.01f);
        _repo.ShipShield.Value.ShouldBe(ShieldForm.Barricade);
    }

    [Test]
    public void PursuitGrowsWithEachKindOfStatus()
    {
        Use(SkillType.Pursuit);
        float plain = Damage(DamageKind.Laser, Laser);
        IStatusTarget host = _enemy.StatusHost;
        _repo.Status.Hit(host, new StatusHit(0, StatusElement.Burn, 5f, 1f, 1f));
        Damage(DamageKind.Laser, Laser).ShouldBe(plain * 1.25f, 0.01f);
        _repo.Status.Hit(host, new StatusHit(1, StatusElement.Corrosion, 5f, 1f, 1f));
        Damage(DamageKind.Laser, Laser).ShouldBe(plain * 1.5f, 0.01f);
    }

    [Test]
    public void AmplifyDoublesTheGainAndGivesControlToPlainWeapons()
    {
        Damage(DamageKind.Laser, Laser);
        System.Enum.GetValues<StatusElement>().ShouldAllBe(element => LevelOf(_enemy, element) == 0);
        Damage(DamageKind.Bullet, Toxic);
        float plain = _repo.Status.Of(_enemy.StatusHost)!.Slots[1].Value;
        Use(SkillType.Amplify);
        Damage(DamageKind.Laser, Laser);
        LevelOf(_enemy, StatusElement.Control).ShouldBeGreaterThan(0);
        _repo.HitEnemy(_near, 10f, DamageKind.Bullet, Toxic);
        _repo.Status.Of(_near.StatusHost)!.Slots[1].Value.ShouldBe(plain * 2f, 0.01f);
    }

    [Test]
    public void ScatterReachesTheNeighbour()
    {
        Damage(DamageKind.Bullet, Toxic);
        LevelOf(_near, StatusElement.Corrosion).ShouldBe(0);
        Use(SkillType.Scatter);
        Damage(DamageKind.Bullet, Toxic);
        LevelOf(_near, StatusElement.Corrosion).ShouldBe(1);
    }

    [Test]
    public void DrainHealsPartOfTheDamageInChunks()
    {
        var heals = new List<float>();
        _repo.ShipHealRequested += heals.Add;
        Use(SkillType.Drain);
        float dealt = Damage(DamageKind.Laser, Laser, atk: 100f);
        heals.Sum().ShouldBe(dealt * 0.12f, 0.01f);
        heals.Count.ShouldBe(1);
        // 倒した後の余りは吸わない
        _enemy.Status.CurrentDur = 5f;
        Damage(DamageKind.Laser, Laser, atk: 1000f);
        heals.Sum().ShouldBe(dealt * 0.12f, 0.7f);
    }

    [Test]
    public void SlowdownCoversOnlyTheShipsSurroundings()
    {
        _repo.NotifyShipArrived(new Vector2(300f, 600f));
        var near = new Vector2(400f, 600f);
        var far = new Vector2(300f, 100f);
        _repo.SlowScaleAt(near).ShouldBe(1f);
        Use(SkillType.Slowdown);
        _repo.SlowScaleAt(near).ShouldBe(1f - SkillCatalog.Get(SkillType.Slowdown).Buff.Slow, 0.001f);
        _repo.SlowScaleAt(far).ShouldBe(1f);
    }

    [Test]
    public void HealOverflowTurnsIntoShellOnlyWhenAsked()
    {
        float shell = 0f;
        _repo.ShipShellRequested += amount => shell += amount;
        _repo.NotifyShipHpChanged(490f, 500f);
        _repo.RequestShipHeal(30f);
        shell.ShouldBe(0f);
        _repo.RequestShipHeal(30f, overflowToShell: true);
        shell.ShouldBe(20f, 0.01f);
    }
}
