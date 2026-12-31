namespace EternalJourney.Common.StatusEffect.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Repositories;
using Godot;
using Shouldly;

/// <summary>
/// 複数の敵が関わる状態異常のルール（番号は docs/状態異常仕様.md 14章の受け入れテスト）
/// </summary>
public class StatusFieldTest : TestClass
{
    private const float FRAME = 1f / 60f;

    /// <summary>
    /// 乱数（既定は、誤射が起きず、照準がずれない値）
    /// </summary>
    private double _roll;

    private StatusField _field = default!;

    private List<IStatusTarget> _defeated = default!;

    public StatusFieldTest(Node testScene) : base(testScene) { }

    [Setup]
    public void Setup()
    {
        _roll = 0.5;
        _field = new StatusField(StatusRules.Config, () => _roll);
        _defeated = new List<IStatusTarget>();
        _field.Defeated += _defeated.Add;
    }

    /// <summary>
    /// ほかの属性が掛かっている敵を、掛け合わせの相手として選ぶ
    /// </summary>
    [Test]
    public void EnemyWithAnotherElementInvitesTheWeapon()
    {
        var enemy = new FakeEnemy();
        _field.Invites(enemy, StatusElement.Burn).ShouldBeFalse();
        _field.Register(enemy, isBoss: false);
        Hit(enemy, 0, StatusElement.Freeze, 10f);
        _field.Invites(enemy, StatusElement.Freeze).ShouldBeFalse();
        _field.Invites(enemy, StatusElement.Burn).ShouldBeTrue();
        _field.ForceLv3(enemy, StatusElement.Control, 1f);
        _field.Advance(FRAME);
        _field.Invites(enemy, StatusElement.Burn).ShouldBeFalse();
    }

    private sealed class FakeEnemy : IStatusTarget
    {
        public Vector2 GlobalPosition { get; set; }
        public bool Shoots { get; set; } = true;
        public float Hp { get; set; } = 1000f;
        public bool IsDefeated => Hp <= 0f;
        public List<StatusDamage> Damages { get; } = new();
        public List<StatusDamage> HpDamages { get; } = new();
        public float HpRateOf(StatusReaction reaction) => HpDamages.Where(d => d.Reaction == reaction).Sum(d => d.HpRate);

        public void TakeStatusDamage(StatusDamage damage)
        {
            // 最大 HP に対する割合のダメージは、別に数える（減らす量は BattleRepo が決める）
            (damage.HpRate > 0f ? HpDamages : Damages).Add(damage);
            Hp -= damage.Amount;
        }
    }

    private FakeEnemy Add(float x = 0f, float hp = 1000f, bool isBoss = false, bool shoots = true)
    {
        var enemy = new FakeEnemy { GlobalPosition = new Vector2(x, 0f), Hp = hp, Shoots = shoots };
        _field.Register(enemy, isBoss);
        return enemy;
    }

    private void Hit(FakeEnemy enemy, int slot, StatusElement element, float gain) =>
        _field.Hit(enemy, new StatusHit(slot, element, gain, 1f, 10f));

    private void Run(float seconds)
    {
        for (int i = 0; i < Mathf.RoundToInt(seconds / FRAME); i++)
        {
            _field.Advance(FRAME);
        }
    }

    private StatusHpDamage Hp(StatusReaction reaction) => _field.Config.Reactions.HpDamage[reaction];

    /// <summary>
    /// 掌握で混乱させる
    /// </summary>
    private void Confuse(FakeEnemy enemy, int slot = 3)
    {
        Hit(enemy, slot, StatusElement.Control, 1000f);
        _field.Advance(FRAME);
        _field.Of(enemy)!.IsConfused.ShouldBeTrue();
    }

    #region 起爆と撃破
    [Test]
    public void ThermalShockHurtsOnlyTheTarget()
    {
        FakeEnemy target = Add();
        FakeEnemy near = Add(50f);
        Hit(target, 0, StatusElement.Burn, 1000f);
        Run(2f);
        Hit(target, 1, StatusElement.Freeze, 1000f);
        Run(0.1f);
        target.Damages.Where(d => d.Reaction == StatusReaction.ThermalShock).ShouldHaveSingleItem().Amount.ShouldBe(30f);
        target.HpRateOf(StatusReaction.ThermalShock).ShouldBe(Hp(StatusReaction.ThermalShock).EnhancedRate);
        near.Damages.ShouldBeEmpty();
        near.HpDamages.ShouldBeEmpty();
    }

    /// <summary>
    /// 最大 HP に対する割合のダメージは防御を無視し、ボスには割合が下がる
    /// </summary>
    [Test]
    public void HpDamageIsScaledDownForBosses()
    {
        FakeEnemy boss = Add(isBoss: true);
        Hit(boss, 0, StatusElement.Burn, 1000f);
        Hit(boss, 1, StatusElement.Freeze, 1000f);
        _field.Advance(FRAME);
        float scale = _field.Config.Profiles.Boss.HpDamageScale;
        scale.ShouldBeLessThan(1f);
        boss.HpDamages.ShouldHaveSingleItem().ShouldBe(new StatusDamage(0f, Reaction: StatusReaction.ThermalShock,
            IgnoresDefence: true, HpRate: Hp(StatusReaction.ThermalShock).EnhancedRate * scale));
    }

    [Test]
    public void T20_DefeatDetonatesOnTheSpot()
    {
        FakeEnemy target = Add();
        FakeEnemy near = Add(149f);
        FakeEnemy far = Add(151f);
        Hit(target, 0, StatusElement.Burn, 1000f);
        Hit(target, 1, StatusElement.Corrosion, 60f);
        _field.Advance(FRAME);
        target.Hp = 0f;
        _field.Advance(FRAME);
        near.Damages.Single().ShouldBe(new StatusDamage(10f, Reaction: StatusReaction.Deflagration));
        near.HpRateOf(StatusReaction.Deflagration).ShouldBe(Hp(StatusReaction.Deflagration).Rate);
        far.Damages.ShouldBeEmpty();
        _defeated.ShouldBe(new[] { target });
        _field.Of(target).ShouldBeNull();
    }

    [Test]
    public void T21_ChainedDeflagrationsAreProcessedOnceEach()
    {
        FakeEnemy first = Add();
        FakeEnemy second = Add(50f, hp: 5f);
        FakeEnemy third = Add(100f);
        foreach (FakeEnemy enemy in new[] { first, second })
        {
            Hit(enemy, 0, StatusElement.Burn, 1000f);
            Hit(enemy, 1, StatusElement.Corrosion, 60f);
        }
        _field.Advance(FRAME);
        first.Hp = 0f;
        _field.Advance(FRAME);
        _defeated.ShouldBe(new[] { first, second });
        third.Damages.Count(d => d.Reaction == StatusReaction.Deflagration).ShouldBe(2);
        Run(1f);
        _defeated.Count.ShouldBe(2);
    }

    [Test]
    public void ReusedEnemyStartsClean()
    {
        FakeEnemy enemy = Add();
        Hit(enemy, 0, StatusElement.Freeze, 1000f);
        _field.Advance(FRAME);
        enemy.Hp = 0f;
        _field.Advance(FRAME);
        enemy.Hp = 10f;
        _field.Register(enemy, isBoss: false);
        _field.Of(enemy)!.LevelOf(StatusElement.Freeze).ShouldBe(0);
        _field.Of(enemy)!.Slots[0].Lv3Count.ShouldBe(0);
    }
    #endregion 起爆と撃破

    #region 掌握と伝染
    [Test]
    public void T26_AnotherControlSlotExtendsTheConfusion()
    {
        FakeEnemy enemy = Add();
        Add(500f);
        Confuse(enemy, slot: 0);
        StatusHolder holder = _field.Of(enemy)!;
        for (int slot = 1; slot < 4; slot++)
        {
            float before = holder.ControlRemaining;
            Hit(enemy, slot, StatusElement.Control, 1000f);
            _field.Advance(FRAME);
            holder.ControlRemaining.ShouldBe(before + 1f, 0.05f);
        }
        // 合計は最長8秒
        Run(7.7f);
        holder.IsConfused.ShouldBeTrue();
        Run(0.4f);
        holder.IsConfused.ShouldBeFalse();
        holder.LevelOf(StatusElement.Control).ShouldBe(1);
    }

    [Test]
    public void T27_ThirdConfusionReleasesTheFirst()
    {
        FakeEnemy[] enemies = { Add(), Add(100f), Add(200f) };
        foreach (FakeEnemy enemy in enemies)
        {
            Confuse(enemy);
        }
        StatusHolder first = _field.Of(enemies[0])!;
        first.IsConfused.ShouldBeFalse();
        _field.Of(enemies[1])!.IsConfused.ShouldBeTrue();
        _field.Of(enemies[2])!.IsConfused.ShouldBeTrue();
        // 10秒間は掌握が溜まらない（最低1の保証もない）
        Run(5f);
        first.LevelOf(StatusElement.Control).ShouldBe(0);
        Hit(enemies[0], 3, StatusElement.Control, 50f);
        first.LevelOf(StatusElement.Control).ShouldBe(0);
        Run(5.1f);
        Hit(enemies[0], 3, StatusElement.Control, 50f);
        first.LevelOf(StatusElement.Control).ShouldBe(2);
    }

    [Test]
    public void T28_ConfusedBulletsInfect()
    {
        FakeEnemy source = Add();
        FakeEnemy target = Add(100f);
        Hit(source, 0, StatusElement.Burn, 60f);
        Hit(source, 1, StatusElement.Freeze, 10f);
        Confuse(source);
        StatusShot shot = _field.PlanShot(source);
        shot.Aim.ShouldBe(target);
        _field.InfectByBullet(source, target, shot.Payload);
        StatusHolder holder = _field.Of(target)!;
        holder.LevelOf(StatusElement.Burn).ShouldBe(1);
        holder.InfectedOf(StatusElement.Burn).Value.ShouldBe(10f);
        // Lv1 の属性はうつらない
        holder.LevelOf(StatusElement.Freeze).ShouldBe(0);
    }

    [Test]
    public void T29_T30_DefeatedWhileConfusedSpreadsLv2ExceptControl()
    {
        FakeEnemy source = Add();
        FakeEnemy near = Add(199f);
        FakeEnemy far = Add(201f);
        var infected = new List<StatusElement>();
        _field.StatusInfected += (_, _, element) => infected.Add(element);
        Hit(source, 0, StatusElement.Burn, 60f);
        Hit(source, 1, StatusElement.Freeze, 60f);
        Confuse(source);
        source.Hp = 0f;
        _field.Advance(FRAME);
        StatusHolder holder = _field.Of(near)!;
        holder.LevelOf(StatusElement.Burn).ShouldBe(2);
        holder.LevelOf(StatusElement.Freeze).ShouldBe(2);
        holder.LevelOf(StatusElement.Control).ShouldBe(0);
        _field.Of(far)!.LevelOf(StatusElement.Burn).ShouldBe(0);
        infected.ShouldBe(new[] { StatusElement.Burn, StatusElement.Freeze });
        // 掌握は直接うつそうとしても、うつらない
        _field.InfectByBullet(source, near, new[] { new StatusPayload(StatusElement.Control, 1f) });
        holder.LevelOf(StatusElement.Control).ShouldBe(0);
    }

    [Test]
    public void T31_ConfusedEnemyWithoutTargetsStopsShooting()
    {
        FakeEnemy first = Add();
        FakeEnemy second = Add(100f);
        Confuse(first);
        _field.ControlDamageScale(first).ShouldBe(0.5f);
        Confuse(second);
        _field.PlanShot(first).CanShoot.ShouldBeFalse();
        _field.ControlDamageScale(first).ShouldBe(1.25f);
    }

    [Test]
    public void T32_BossIsNeverConfused()
    {
        FakeEnemy boss = Add(isBoss: true);
        for (int i = 0; i < 100; i++)
        {
            Hit(boss, 0, StatusElement.Control, 50f);
            _field.Advance(FRAME);
        }
        StatusHolder holder = _field.Of(boss)!;
        holder.IsConfused.ShouldBeFalse();
        holder.LevelOf(StatusElement.Control).ShouldBe(2);
        holder.Slots[0].Value.ShouldBe(99f);
    }

    [Test]
    public void ControlLevelsChangeTheAim()
    {
        FakeEnemy enemy = Add();
        FakeEnemy other = Add(100f);
        _field.PlanShot(enemy).ShouldBe(new StatusShot(true, null, 0f, Array.Empty<StatusPayload>()));
        Hit(enemy, 0, StatusElement.Control, 10f);
        _roll = 0;
        // Lv1: 照準がぶれるだけ
        StatusShot shot = _field.PlanShot(enemy);
        shot.AimErrorDegrees.ShouldBe(-10f, 0.001f);
        shot.Aim.ShouldBeNull();
        // Lv2: 誤射もする
        Hit(enemy, 0, StatusElement.Control, 40f);
        _field.PlanShot(enemy).Aim.ShouldBe(other);
        _roll = 0.5;
        _field.PlanShot(enemy).Aim.ShouldBeNull();
        // ほかの敵がいなければ誤射しない
        _roll = 0;
        _field.Unregister(other);
        _field.PlanShot(enemy).Aim.ShouldBeNull();
    }
    #endregion 掌握と伝染

    #region ダメージ
    [Test]
    public void BurnHurtsOnShootingOrMoving()
    {
        FakeEnemy shooter = Add();
        FakeEnemy rammer = Add(500f, shoots: false);
        Hit(shooter, 0, StatusElement.Burn, 90f);
        Hit(rammer, 0, StatusElement.Burn, 90f);
        _field.BurnOnShot(shooter);
        shooter.Damages.ShouldBe(new[] { new StatusDamage(2f, Element: StatusElement.Burn) });
        Run(1.05f);
        shooter.Damages.Count.ShouldBe(1);
        rammer.Damages.ShouldBe(new[] { new StatusDamage(2f, Element: StatusElement.Burn) });
    }

    [Test]
    public void LeakageReachesThreeNearestAndDoesNotChain()
    {
        FakeEnemy[] enemies = { Add(), Add(140f), Add(30f), Add(60f), Add(90f), Add(160f) };
        // 隣の敵も漏電しているが、放電では起きない
        foreach (FakeEnemy enemy in new[] { enemies[0], enemies[2] })
        {
            Hit(enemy, 0, StatusElement.Shock, 60f);
            Hit(enemy, 1, StatusElement.ArmorBreak, 60f);
        }
        _field.Advance(FRAME);
        _field.Of(enemies[0])!.IsActive(StatusReaction.Leakage).ShouldBeTrue();
        _field.Hit(enemies[0], null);
        _field.Advance(FRAME);
        enemies.Where(e => e.HpDamages.Count == 1).ShouldBe(enemies[2..5]);
        enemies.Sum(e => e.HpDamages.Count).ShouldBe(3);
        enemies[2].HpDamages[0].ShouldBe(
            new StatusDamage(0f, Reaction: StatusReaction.Leakage, IgnoresDefence: true, HpRate: Hp(StatusReaction.Leakage).Rate));
        // 0.2秒に1回まで
        _field.Hit(enemies[0], null);
        _field.Advance(FRAME);
        enemies[2].HpDamages.Count.ShouldBe(1);
        Run(0.25f);
        _field.Hit(enemies[0], null);
        _field.Advance(FRAME);
        enemies[2].HpDamages.Count.ShouldBe(2);
    }

    /// <summary>
    /// 暴発・延焼は敵が撃つたび、浸透・電解は腐食のダメージのたびに、最大 HP に対する割合のダメージが足される
    /// </summary>
    [Test]
    public void SustainedReactionsAddHpDamage()
    {
        FakeEnemy misfire = Add();
        FakeEnemy spreadfire = Add(1000f);
        FakeEnemy electrolysis = Add(2000f);
        FakeEnemy permeation = Add(3000f);
        foreach ((FakeEnemy enemy, StatusElement first, StatusElement second) in new[]
        {
            (misfire, StatusElement.Burn, StatusElement.Shock),
            (spreadfire, StatusElement.Burn, StatusElement.ArmorBreak),
            (electrolysis, StatusElement.Corrosion, StatusElement.Shock),
            (permeation, StatusElement.Corrosion, StatusElement.Freeze),
        })
        {
            Hit(enemy, 0, first, 60f);
            Hit(enemy, 1, second, 60f);
        }
        _field.Advance(FRAME);
        _field.BurnOnShot(misfire);
        _field.BurnOnShot(spreadfire);
        misfire.HpRateOf(StatusReaction.Misfire).ShouldBe(Hp(StatusReaction.Misfire).Rate);
        spreadfire.HpRateOf(StatusReaction.Spreadfire).ShouldBe(Hp(StatusReaction.Spreadfire).Rate);

        Run(0.52f);
        electrolysis.HpRateOf(StatusReaction.Electrolysis).ShouldBe(Hp(StatusReaction.Electrolysis).Rate * 2f, 0.0001f);
        permeation.HpRateOf(StatusReaction.Permeation).ShouldBe(Hp(StatusReaction.Permeation).Rate, 0.0001f);
    }

    /// <summary>
    /// 崩壊した敵は、動くたびにダメージを受ける
    /// </summary>
    [Test]
    public void CollapsingEnemyIsHurtByMoving()
    {
        FakeEnemy moving = Add();
        FakeEnemy still = Add(1000f);
        foreach (FakeEnemy enemy in new[] { moving, still })
        {
            Hit(enemy, 0, StatusElement.Corrosion, 60f);
            Hit(enemy, 1, StatusElement.ArmorBreak, 60f);
        }
        _field.Advance(FRAME);
        for (int i = 0; i < 10; i++)
        {
            moving.GlobalPosition += new Vector2(0f, _field.Config.Reactions.Collapse.Distance / 4f);
            _field.Advance(FRAME);
        }
        moving.HpRateOf(StatusReaction.Collapse).ShouldBe(Hp(StatusReaction.Collapse).Rate * 2f, 0.0001f);
        still.HpDamages.ShouldBeEmpty();
    }

    /// <summary>
    /// 粉砕の弾が当たると、続けて最大 HP に対する割合のダメージを1回だけ受ける
    /// </summary>
    [Test]
    public void ShatterAddsHpDamageOnce()
    {
        FakeEnemy enemy = Add();
        Hit(enemy, 0, StatusElement.Freeze, 1000f);
        Hit(enemy, 1, StatusElement.ArmorBreak, 1000f);
        _field.Advance(FRAME);
        enemy.HpDamages.ShouldBeEmpty();
        _field.TakeShatter(enemy, 0).ShouldBe(1f);
        _field.TakeShatter(enemy, 1).ShouldBeGreaterThan(1f);
        _field.TakeShatter(enemy, 1).ShouldBe(1f);
        Run(0.1f);
        enemy.HpDamages.ShouldHaveSingleItem().HpRate.ShouldBe(Hp(StatusReaction.Shatter).EnhancedRate);
    }

    /// <summary>
    /// 停止している敵だけ、受けるダメージが増える
    /// </summary>
    [Test]
    public void HaltedEnemyTakesMoreDamage()
    {
        FakeEnemy enemy = Add();
        _field.DamageTakenScale(enemy).ShouldBe(1f);
        Hit(enemy, 0, StatusElement.Freeze, 1000f);
        Hit(enemy, 1, StatusElement.Shock, 1000f);
        _field.Advance(FRAME);
        _field.DamageTakenScale(enemy).ShouldBe(_field.Config.Reactions.Halt.DamageTaken);
        Run(_field.Config.Reactions.Halt.Duration + 0.1f);
        _field.DamageTakenScale(enemy).ShouldBe(1f);
    }
    #endregion ダメージ

    #region 武器を通さない状態異常
    /// <summary>
    /// SPスキルは、溜まり方によらず Lv3 にする。決まった長さだけ続き、ボスは半分になる
    /// </summary>
    [Test]
    public void ForcedLv3LastsForItsOwnDuration()
    {
        FakeEnemy enemy = Add();
        FakeEnemy boss = Add(300f, isBoss: true);
        StatusProfile normal = _field.Config.Profiles.Normal;
        _field.ForceLv3(enemy, StatusElement.Freeze, 1f);
        _field.ForceLv3(boss, StatusElement.Freeze, 1f);
        Run(_field.Config.Profiles.Boss.ForcedLv3Duration - 0.2f);
        _field.Of(boss)!.LevelOf(StatusElement.Freeze).ShouldBe(3);
        Run(0.4f);
        _field.Of(boss)!.LevelOf(StatusElement.Freeze).ShouldBeLessThan(3);
        _field.Of(enemy)!.LevelOf(StatusElement.Freeze).ShouldBe(3);
        Run(normal.ForcedLv3Duration - _field.Config.Profiles.Boss.ForcedLv3Duration);
        _field.Of(enemy)!.LevelOf(StatusElement.Freeze).ShouldBeLessThan(3);
    }

    /// <summary>
    /// 支配は数の上限を超えて混乱させ、ボスにも効く
    /// </summary>
    [Test]
    public void DominateConfusesEveryoneIncludingBosses()
    {
        FakeEnemy[] enemies = { Add(), Add(100f), Add(200f), Add(300f, isBoss: true) };
        foreach (FakeEnemy enemy in enemies)
        {
            _field.ForceLv3(enemy, StatusElement.Control, 1f);
        }
        _field.Advance(FRAME);
        enemies.ShouldAllBe(enemy => _field.Of(enemy)!.IsConfused);
        Run(_field.Config.Profiles.Boss.DominateDuration);
        _field.Of(enemies[3])!.IsConfused.ShouldBeFalse();
        _field.Of(enemies[0])!.IsConfused.ShouldBeTrue();
    }

    /// <summary>
    /// 起爆は、掛かっている状態異常を Lv3 に引き上げ、すでに Lv3 の敵には掛け合わせを起こす
    /// </summary>
    [Test]
    public void IgniteRaisesThenDetonates()
    {
        FakeEnemy enemy = Add();
        _field.Ignite(enemy).ShouldBeFalse();
        Hit(enemy, 0, StatusElement.Burn, 10f);
        _field.Ignite(enemy).ShouldBeTrue();
        _field.Of(enemy)!.LevelOf(StatusElement.Burn).ShouldBe(3);
        _field.Of(enemy)!.LevelOf(StatusElement.Freeze).ShouldBe(0);
        enemy.Damages.ShouldBeEmpty();

        var triggered = new List<StatusReaction>();
        _field.ReactionTriggered += (_, reaction, _) => triggered.Add(reaction);
        _field.Ignite(enemy).ShouldBeTrue();
        _field.Advance(FRAME);
        triggered.Count.ShouldBe(1);
    }

    /// <summary>
    /// 拡散は、まわりの敵にも決めた割合だけ溜める
    /// </summary>
    [Test]
    public void ScatterSharesPartOfTheGain()
    {
        FakeEnemy target = Add();
        FakeEnemy near = Add(60f);
        FakeEnemy far = Add(900f);
        _field.Scatter(target, new StatusHit(0, StatusElement.Burn, 20f, 1f, 10f), 0.5f);
        _field.Of(near)!.Slots[0].Value.ShouldBe(10f, 0.01f);
        _field.Of(far)!.Slots[0].Value.ShouldBe(0f);
        _field.Of(target)!.Slots[0].Value.ShouldBe(0f);
    }

    /// <summary>
    /// 固着している間は、ゲージが減らない
    /// </summary>
    [Test]
    public void HeldGaugesDoNotDecay()
    {
        FakeEnemy enemy = Add();
        Hit(enemy, 0, StatusElement.Burn, 40f);
        _field.Held = true;
        Run(8f);
        _field.Of(enemy)!.Slots[0].Value.ShouldBe(40f, 0.01f);
        _field.Held = false;
        Run(8f);
        _field.Of(enemy)!.Slots[0].Value.ShouldBeLessThan(40f);
    }

    /// <summary>
    /// 倒れた敵の腐食が、範囲の敵に Lv2 でうつる
    /// </summary>
    [Test]
    public void SpreadCopiesTheElementToTheNeighbours()
    {
        FakeEnemy source = Add();
        FakeEnemy near = Add(100f);
        FakeEnemy far = Add(200f);
        _field.Spread(source, StatusElement.Corrosion, 130f, 0.6f);
        _field.Of(near)!.LevelOf(StatusElement.Corrosion).ShouldBe(0);
        Hit(source, 0, StatusElement.Corrosion, 10f);
        _field.Spread(source, StatusElement.Corrosion, 130f, 0.6f);
        _field.Of(near)!.LevelOf(StatusElement.Corrosion).ShouldBe(2);
        _field.Of(far)!.LevelOf(StatusElement.Corrosion).ShouldBe(0);
    }

    /// <summary>
    /// 時間を進める前に倒れた敵も、その場で撃破の処理が済む
    /// </summary>
    [Test]
    public void DefeatIsProcessedImmediatelyOnce()
    {
        FakeEnemy target = Add();
        FakeEnemy near = Add(50f);
        Hit(target, 0, StatusElement.Burn, 1000f);
        Hit(target, 1, StatusElement.Corrosion, 60f);
        _field.Advance(FRAME);
        target.Hp = 0f;
        _field.Defeat(target);
        _field.Defeat(target);
        near.Damages.Count.ShouldBe(1);
        _defeated.ShouldBe(new[] { target });
    }
    #endregion 武器を通さない状態異常
}
