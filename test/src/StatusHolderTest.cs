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
/// 敵1体の状態異常のルール（番号は docs/状態異常仕様.md 14章の受け入れテスト）
/// </summary>
public class StatusHolderTest : TestClass
{
    private const float FRAME = 1f / 60f;

    public StatusHolderTest(Node testScene) : base(testScene) { }

    private static StatusHolder Create(bool isBoss = false) => new(StatusRules.Config, isBoss);

    /// <summary>
    /// 基礎威力を基準に合わせ、破甲の補正を 1 にした命中
    /// </summary>
    private static void Hit(StatusHolder holder, int slot, StatusElement element, float gain, float damage = 10f, float power = 1f) =>
        holder.Hit(new StatusHit(slot, element, gain, power, damage));

    private static void Step(StatusHolder holder, float delta = FRAME)
    {
        holder.Tick(delta);
        holder.Promote();
        holder.Expire();
        holder.Sustain(delta);
    }

    /// <summary>
    /// 1フレームずつ進める。毎フレームの前に action を行う
    /// </summary>
    private static void Run(StatusHolder holder, float seconds, Action? action = null)
    {
        for (int i = 0; i < Mathf.RoundToInt(seconds / FRAME); i++)
        {
            action?.Invoke();
            Step(holder);
        }
    }

    /// <summary>
    /// その枠を Lv3 にする
    /// </summary>
    private static void RaiseToLv3(StatusHolder holder, int slot, StatusElement element)
    {
        Hit(holder, slot, element, 1000f);
        holder.Promote();
    }

    private static List<StatusDetonation> Record(StatusHolder holder)
    {
        var detonations = new List<StatusDetonation>();
        holder.Detonated += detonations.Add;
        return detonations;
    }

    #region ゲージ
    [Test]
    public void T01_OneWeakHitKeepsLv1ForTwoSeconds()
    {
        StatusHolder holder = Create();
        Hit(holder, 0, StatusElement.Burn, 1f);
        holder.Slots[0].Value.ShouldBe(1f);
        holder.LevelOf(StatusElement.Burn).ShouldBe(1);
        Run(holder, 1.95f);
        holder.LevelOf(StatusElement.Burn).ShouldBe(1);
        Run(holder, 0.15f);
        holder.LevelOf(StatusElement.Burn).ShouldBe(0);
    }

    [Test]
    public void T01b_TinyGainIsRaisedToTheMinimum()
    {
        StatusHolder holder = Create();
        Hit(holder, 0, StatusElement.Burn, 0.01f);
        holder.Slots[0].Value.ShouldBe(1f);
    }

    [Test]
    public void T02_Lv2StartsAtForty()
    {
        StatusHolder holder = Create();
        Hit(holder, 0, StatusElement.Freeze, 39f);
        holder.LevelOf(StatusElement.Freeze).ShouldBe(1);
        Hit(holder, 0, StatusElement.Freeze, 1f);
        holder.LevelOf(StatusElement.Freeze).ShouldBe(2);
    }

    private static readonly float[] _normalRequired = { 100f, 150f, 225f };

    private static readonly float[] _bossRequired = { 100f, 150f, 200f, 200f };

    [Test]
    public void T03_NormalEnemyNeedsMoreEachTime() => RequiredValues(isBoss: false, 3).ShouldBe(_normalRequired);

    [Test]
    public void T04_BossRequirementIsCapped() => RequiredValues(isBoss: true, 4).ShouldBe(_bossRequired);

    private static float[] RequiredValues(bool isBoss, int count)
    {
        StatusHolder holder = Create(isBoss);
        StatusProfiles profiles = StatusRules.Config.Profiles;
        StatusProfile profile = isBoss ? profiles.Boss : profiles.Normal;
        var values = new float[count];
        for (int i = 0; i < count; i++)
        {
            values[i] = holder.Slots[0].Lv3Required(profile);
            // 必要量の手前では Lv3 にならない
            float missing = values[i] - holder.Slots[0].Value;
            Hit(holder, 0, StatusElement.Freeze, missing - 1f);
            holder.Promote();
            holder.Slots[0].IsLv3.ShouldBeFalse();
            Hit(holder, 0, StatusElement.Freeze, 1f);
            holder.Promote();
            holder.Slots[0].IsLv3.ShouldBeTrue();
            // ボスは半減が終わるまで待つ
            Run(holder, profile.Lv3Duration + profile.HalfGainDuration + 0.1f);
            holder.Slots[0].IsLv3.ShouldBeFalse();
        }
        return values;
    }

    /// <summary>
    /// 実際の設定でも、Lv の並びとボスの上限が崩れていない
    /// </summary>
    [Test]
    public void ThresholdsOfTheRealConfigAreConsistent()
    {
        StatusConfig config = StatusConfigReader.Load();
        config.Gauge.Lv2Threshold.ShouldBeInRange(config.Gauge.ResetValue + 1f, config.Gauge.Lv3Threshold - 1f);
        // 混乱した敵を倒したときの伝染は、Lv2 まで
        config.Infection.DeathValue.ShouldBeInRange(config.Gauge.Lv2Threshold, config.Gauge.Lv3Threshold - 1f);
        // ボスは混乱しない
        config.Profiles.Boss.ControlValueMax!.Value.ShouldBeInRange(config.Gauge.Lv2Threshold, config.Gauge.Lv3Threshold - 1f);
        config.Profiles.Boss.Lv3ThresholdMax!.Value.ShouldBeGreaterThan(config.Gauge.Lv3Threshold);
    }

    [Test]
    public void T05_HitsDuringLv3ChangeNothing()
    {
        StatusHolder holder = Create();
        RaiseToLv3(holder, 0, StatusElement.Freeze);
        Run(holder, 1f);
        (float value, float remaining) = (holder.Slots[0].Value, holder.Slots[0].Lv3Remaining);
        Hit(holder, 0, StatusElement.Freeze, 50f);
        holder.Slots[0].Value.ShouldBe(value);
        holder.Slots[0].Lv3Remaining.ShouldBe(remaining);
    }

    [Test]
    public void T06_GaugesAreSeparatePerSlot()
    {
        StatusHolder holder = Create();
        Hit(holder, 1, StatusElement.Burn, 10f);
        Hit(holder, 0, StatusElement.Burn, 30f);
        holder.Slots[0].Value.ShouldBe(30f);
        holder.Slots[1].Value.ShouldBe(10f);
    }

    [Test]
    public void T07_DecayStartsAfterTheDelayOfEachElement()
    {
        StatusHolder holder = Create();
        Hit(holder, 0, StatusElement.Corrosion, 90f);
        Hit(holder, 1, StatusElement.Burn, 90f);
        Run(holder, 0.95f);
        holder.Slots[1].Value.ShouldBe(90f);
        Run(holder, 1.05f);
        holder.Slots[1].Value.ShouldBe(50f, 1f);
        Run(holder, 0.95f);
        holder.Slots[0].Value.ShouldBe(90f);
        Run(holder, 1.05f);
        holder.Slots[0].Value.ShouldBe(80f, 1f);
    }

    /// <summary>
    /// 属性補正（4.3）
    /// </summary>
    [Test]
    public void ElementMultipliers()
    {
        // 感電: 1秒以内の連続命中で最大2倍
        StatusHolder shock = Create();
        Hit(shock, 0, StatusElement.Shock, 1f);
        Hit(shock, 0, StatusElement.Shock, 1f);
        shock.Slots[0].Value.ShouldBe(2.1f, 0.001f);
        for (int i = 0; i < 20; i++)
        {
            Hit(shock, 0, StatusElement.Shock, 1f);
        }
        float before = shock.Slots[0].Value;
        Hit(shock, 0, StatusElement.Shock, 1f);
        (shock.Slots[0].Value - before).ShouldBe(2f, 0.001f);
        Run(shock, 1f);
        before = shock.Slots[0].Value;
        Hit(shock, 0, StatusElement.Shock, 1f);
        (shock.Slots[0].Value - before).ShouldBe(1f, 0.001f);

        // 破甲: 弾の基礎威力に比例し、0.5〜3倍
        foreach ((float damage, float expected) in new[] { (1f, 5f), (20f, 20f), (500f, 30f) })
        {
            StatusHolder armor = Create();
            Hit(armor, 0, StatusElement.ArmorBreak, 10f, damage);
            armor.Slots[0].Value.ShouldBe(expected, 0.001f);
        }

        // 掌握: Lv2 以上のほかの属性1種類ごとに +50%
        StatusHolder control = Create();
        Hit(control, 0, StatusElement.Burn, 50f);
        Hit(control, 1, StatusElement.Freeze, 50f);
        Hit(control, 2, StatusElement.Shock, 10f);
        Hit(control, 3, StatusElement.Control, 10f);
        control.Slots[3].Value.ShouldBe(20f, 0.001f);
    }

    /// <summary>
    /// ボスは Lv1 に戻した後の5秒間、蓄積量が半分になる
    /// </summary>
    [Test]
    public void BossGainsHalfAfterLv3()
    {
        StatusHolder holder = Create(isBoss: true);
        RaiseToLv3(holder, 0, StatusElement.Freeze);
        Run(holder, 5.1f);
        holder.Slots[0].IsLv3.ShouldBeFalse();
        float before = holder.Slots[0].Value;
        Hit(holder, 0, StatusElement.Freeze, 10f);
        (holder.Slots[0].Value - before).ShouldBe(5f, 0.001f);
        Run(holder, 5f);
        before = holder.Slots[0].Value;
        Hit(holder, 0, StatusElement.Freeze, 10f);
        (holder.Slots[0].Value - before).ShouldBe(10f, 0.001f);
    }
    #endregion ゲージ

    #region 増幅
    [Test]
    public void T08_BurnContributionsAreWeighted()
    {
        StatusHolder holder = Create();
        Hit(holder, 2, StatusElement.Burn, 1f);
        Hit(holder, 1, StatusElement.Burn, 50f);
        RaiseToLv3(holder, 0, StatusElement.Burn);
        holder.BurnPerShot.Amount.ShouldBe(5.3f, 0.001f);
    }

    [Test]
    public void T09_FourLv3Corrosions()
    {
        StatusHolder holder = Create();
        RaiseAll(holder, StatusElement.Corrosion);
        // 毎秒8 を 0.5 秒ごとに分けて受ける
        holder.TakeCorrosion(0.4f, out int ticks).ShouldBe(0f);
        ticks.ShouldBe(0);
        holder.TakeCorrosion(0.1f, out ticks).ShouldBe(4f, 0.001f);
        ticks.ShouldBe(1);
        holder.TakeCorrosion(1f, out ticks).ShouldBe(8f, 0.001f);
        ticks.ShouldBe(2);
    }

    [Test]
    public void T10_FourLv3ArmorBreaks()
    {
        StatusHolder holder = Create();
        RaiseAll(holder, StatusElement.ArmorBreak);
        holder.DefenceScale.ShouldBe(0.2f, 0.001f);
    }

    [Test]
    public void T11_FourLv3Freezes()
    {
        StatusHolder holder = Create();
        RaiseAll(holder, StatusElement.Freeze);
        holder.MoveSpeedScale.ShouldBe(0.1f, 0.001f);
    }

    [Test]
    public void T12_InfectedGaugeIsComparedNotAdded()
    {
        StatusHolder holder = Create();
        Hit(holder, 0, StatusElement.Burn, 1f);
        holder.Infect(StatusElement.Burn, 60f, 1f);
        holder.BurnPerShot.Amount.ShouldBe(2f, 0.001f);
    }

    [Test]
    public void ShockSlowsFiring()
    {
        StatusHolder holder = Create();
        RaiseToLv3(holder, 0, StatusElement.Shock);
        holder.FireIntervalScale.ShouldBe(2f, 0.001f);
        Hit(holder, 1, StatusElement.Shock, 1f);
        holder.FireIntervalScale.ShouldBe(1f / 0.48f, 0.001f);
    }

    private static void RaiseAll(StatusHolder holder, StatusElement element)
    {
        for (int slot = 0; slot < StatusHolder.SLOT_COUNT; slot++)
        {
            RaiseToLv3(holder, slot, element);
        }
    }
    #endregion 増幅

    #region 起爆
    [Test]
    public void T13_NoReactionWhenPartnerIsLv1()
    {
        StatusHolder holder = Create();
        List<StatusDetonation> detonations = Record(holder);
        RaiseToLv3(holder, 0, StatusElement.Burn);
        Run(holder, 5.05f, () => KeepAt(holder, 1, StatusElement.Freeze, 20f));
        detonations.ShouldBeEmpty();
        holder.LevelOf(StatusElement.Burn).ShouldBe(1);
        holder.Slots[1].Value.ShouldBe(20f, 1f);
    }

    /// <summary>
    /// 相手が Lv2 のままなら、Lv3 が終わっても起爆しない
    /// </summary>
    [Test]
    public void T14_Lv2PartnerDoesNotDetonate()
    {
        StatusHolder holder = Create();
        List<StatusDetonation> detonations = Record(holder);
        RaiseToLv3(holder, 0, StatusElement.Burn);
        Run(holder, 5.05f, () => KeepAt(holder, 1, StatusElement.Freeze, 60f));
        detonations.ShouldBeEmpty();
        holder.LevelOf(StatusElement.Burn).ShouldBe(1);
        holder.LevelOf(StatusElement.Freeze).ShouldBe(2);
    }

    /// <summary>
    /// もう1つが Lv3 になった瞬間に起爆し、どちらの Lv3 も5秒続く
    /// </summary>
    [Test]
    public void T15_DetonatesTheMomentThePartnerReachesLv3()
    {
        StatusHolder holder = Create();
        List<StatusDetonation> detonations = Record(holder);
        Hit(holder, 0, StatusElement.Burn, 1000f, power: 7f);
        Run(holder, 2f);
        detonations.ShouldBeEmpty();
        Hit(holder, 1, StatusElement.Freeze, 1000f, power: 3f);
        Step(holder);
        // 威力は、後から Lv3 になった武器のもの
        detonations.ShouldBe(new[] { new StatusDetonation(StatusReaction.ThermalShock, true, 3f) });
        holder.LevelOf(StatusElement.Burn).ShouldBe(3);
        holder.LevelOf(StatusElement.Freeze).ShouldBe(3);
        Run(holder, 2.9f);
        holder.LevelOf(StatusElement.Burn).ShouldBe(3);
        Run(holder, 0.2f);
        holder.LevelOf(StatusElement.Burn).ShouldBe(1);
        holder.LevelOf(StatusElement.Freeze).ShouldBe(3);
        Run(holder, 2f);
        holder.LevelOf(StatusElement.Freeze).ShouldBe(1);
        detonations.Count.ShouldBe(1);
    }

    [Test]
    public void T16_TwoLv2DoNotDetonate()
    {
        StatusHolder holder = Create();
        List<StatusDetonation> detonations = Record(holder);
        Run(holder, 6f, () =>
        {
            KeepAt(holder, 0, StatusElement.Burn, 60f);
            KeepAt(holder, 1, StatusElement.Freeze, 60f);
        });
        detonations.ShouldBeEmpty();
        holder.LevelOf(StatusElement.Burn).ShouldBe(2);
    }

    /// <summary>
    /// 同じ組は、どちらかの Lv3 が続く間は再び起爆しない。両方が終わった後の、次の機会には起爆する
    /// </summary>
    [Test]
    public void T17_SamePairDetonatesOncePerChance()
    {
        StatusHolder holder = Create();
        List<StatusDetonation> detonations = Record(holder);
        RaiseToLv3(holder, 0, StatusElement.Burn);
        RaiseToLv3(holder, 1, StatusElement.Freeze);
        Run(holder, 4f);
        // 同じ属性の別の武器が Lv3 になり、間隔（3秒）も過ぎているが、まだ同じ機会
        RaiseToLv3(holder, 2, StatusElement.Burn);
        Run(holder, 2f);
        RaiseToLv3(holder, 1, StatusElement.Freeze);
        Run(holder, 2.9f);
        detonations.Count.ShouldBe(1);
        // 凍結の Lv3 が終わるまで待つ
        Run(holder, 2.2f);
        holder.LevelOf(StatusElement.Burn).ShouldBeLessThan(3);
        holder.LevelOf(StatusElement.Freeze).ShouldBeLessThan(3);
        RaiseToLv3(holder, 0, StatusElement.Burn);
        RaiseToLv3(holder, 1, StatusElement.Freeze);
        Step(holder);
        detonations.Count.ShouldBe(2);
    }

    /// <summary>
    /// 違う組なら同じ機会でも起きる。起爆どうしは1秒空ける。武器枠番号の若い組が先
    /// </summary>
    [Test]
    public void T18_T19_DifferentPairsDetonateInOrder()
    {
        StatusHolder holder = Create();
        List<StatusDetonation> detonations = Record(holder);
        RaiseToLv3(holder, 0, StatusElement.Freeze);
        RaiseToLv3(holder, 1, StatusElement.Corrosion);
        RaiseToLv3(holder, 2, StatusElement.Burn);
        Run(holder, 0.95f);
        detonations.Select(d => d.Reaction).ShouldBe(new[] { StatusReaction.ThermalShock });
        Run(holder, 0.1f);
        detonations.Select(d => d.Reaction).ShouldBe(new[] { StatusReaction.ThermalShock, StatusReaction.Deflagration });
        Run(holder, 6f);
        detonations.Count.ShouldBe(2);
    }

    /// <summary>
    /// 倒したときの爆燃は、この機会にもう起きていれば起きない
    /// </summary>
    [Test]
    public void DefeatDoesNotRepeatTheDeflagration()
    {
        StatusHolder holder = Create();
        RaiseToLv3(holder, 0, StatusElement.Burn);
        RaiseToLv3(holder, 1, StatusElement.Corrosion);
        holder.DetonateOnDefeat().ShouldBe(new StatusDetonation(StatusReaction.Deflagration, true, 1f));
        List<StatusDetonation> detonations = Record(holder);
        Step(holder);
        detonations.Count.ShouldBe(1);
        holder.DetonateOnDefeat().ShouldBeNull();
    }

    /// <summary>
    /// 片方が Lv3 で相手が Lv2 になったら、起爆が近いことを1回だけ知らせる
    /// </summary>
    [Test]
    public void WarnsOncePerChance()
    {
        StatusHolder holder = Create();
        int warnings = 0;
        holder.DetonationWarning += () => warnings++;
        RaiseToLv3(holder, 0, StatusElement.Burn);
        Run(holder, 1f, () => KeepAt(holder, 1, StatusElement.Freeze, 20f));
        warnings.ShouldBe(0);
        Run(holder, 3f, () => KeepAt(holder, 1, StatusElement.Freeze, 60f));
        warnings.ShouldBe(1);
    }
    #endregion 起爆

    #region 継続型
    [Test]
    public void T22_MisfireTriplesTheBurn()
    {
        StatusHolder holder = Create();
        Hit(holder, 0, StatusElement.Burn, 50f);
        Hit(holder, 1, StatusElement.Shock, 50f);
        holder.BurnPerShot.Amount.ShouldBe(2f, 0.001f);
        Step(holder);
        holder.IsActive(StatusReaction.Misfire).ShouldBeTrue();
        holder.BurnPerShot.Amount.ShouldBe(6f, 0.001f);
    }

    [Test]
    public void T23_EndedReactionRestsForThreeSeconds()
    {
        StatusHolder holder = Create();
        var ended = new List<StatusReaction>();
        holder.ReactionEnded += ended.Add;
        Hit(holder, 1, StatusElement.Shock, 41f);
        // 感電だけが減って Lv1 に下がる
        Run(holder, 1.5f, () => KeepAt(holder, 0, StatusElement.Burn, 60f));
        ended.ShouldBe(new[] { StatusReaction.Misfire });
        void KeepBoth()
        {
            KeepAt(holder, 0, StatusElement.Burn, 60f);
            KeepAt(holder, 1, StatusElement.Shock, 60f);
        }
        Run(holder, 2f, KeepBoth);
        holder.IsActive(StatusReaction.Misfire).ShouldBeFalse();
        Run(holder, 1.1f, KeepBoth);
        holder.IsActive(StatusReaction.Misfire).ShouldBeTrue();
    }

    [Test]
    public void T24_BossSustainStopsAndRests()
    {
        StatusHolder holder = Create(isBoss: true);
        void KeepBoth()
        {
            KeepAt(holder, 0, StatusElement.Burn, 60f);
            KeepAt(holder, 1, StatusElement.Shock, 60f);
        }
        Run(holder, 4.9f, KeepBoth);
        holder.IsActive(StatusReaction.Misfire).ShouldBeTrue();
        Run(holder, 0.2f, KeepBoth);
        holder.IsActive(StatusReaction.Misfire).ShouldBeFalse();
        Run(holder, 4.7f, KeepBoth);
        holder.IsActive(StatusReaction.Misfire).ShouldBeFalse();
        Run(holder, 0.3f, KeepBoth);
        holder.IsActive(StatusReaction.Misfire).ShouldBeTrue();
    }

    /// <summary>
    /// 崩壊は、動いた距離に応じてダメージを受ける。止まっている間は受けず、防御は下がらない
    /// </summary>
    [Test]
    public void T25_CollapseHurtsOnlyWhileMoving()
    {
        StatusHolder holder = Create();
        float distance = StatusRules.Config.Reactions.Collapse.Distance;
        holder.TakeCollapse(Vector2.Zero).ShouldBe(0);
        Hit(holder, 0, StatusElement.Corrosion, 60f);
        Hit(holder, 1, StatusElement.ArmorBreak, 60f);
        Step(holder);
        holder.IsActive(StatusReaction.Collapse).ShouldBeTrue();
        holder.DefenceScale.ShouldBe(0.75f, 0.001f);
        // 崩壊が始まった位置から数える
        holder.TakeCollapse(new Vector2(500f, 0f)).ShouldBe(0);
        holder.TakeCollapse(new Vector2(500f, 0f)).ShouldBe(0);
        holder.TakeCollapse(new Vector2(500f, distance * 0.6f)).ShouldBe(0);
        holder.TakeCollapse(new Vector2(500f, distance * 1.2f)).ShouldBe(1);
        holder.TakeCollapse(new Vector2(500f, distance * 1.2f)).ShouldBe(0);
        // 一気に飛び去っても、1回に受けるのは1回まで
        holder.TakeCollapse(new Vector2(500f, distance * 50f)).ShouldBe(1);
        holder.TakeCollapse(new Vector2(500f, distance * 50f)).ShouldBe(0);
        // 終わったら受けない
        Run(holder, 20f);
        holder.IsActive(StatusReaction.Collapse).ShouldBeFalse();
        holder.TakeCollapse(new Vector2(0f, 0f)).ShouldBe(0);
        holder.HpRateOf(StatusReaction.Collapse).ShouldBe(0f);
    }

    /// <summary>
    /// 始まるのは1秒に1つまで。武器枠番号の若い組が先
    /// </summary>
    [Test]
    public void SustainedReactionsStartOneByOne()
    {
        StatusHolder holder = Create();
        var started = new List<StatusReaction>();
        holder.ReactionTriggered += (reaction, _) => started.Add(reaction);
        void Keep()
        {
            KeepAt(holder, 0, StatusElement.Shock, 60f);
            KeepAt(holder, 1, StatusElement.Corrosion, 60f);
            KeepAt(holder, 2, StatusElement.Burn, 60f);
        }
        Run(holder, 0.5f, Keep);
        started.ShouldBe(new[] { StatusReaction.Electrolysis });
        Run(holder, 1f, Keep);
        started.ShouldBe(new[] { StatusReaction.Electrolysis, StatusReaction.Misfire });
    }

    [Test]
    public void ElectrolysisHalvesTheIntervalAndPermeationStopsDecay()
    {
        StatusHolder holder = Create();
        Hit(holder, 0, StatusElement.Corrosion, 50f);
        Hit(holder, 1, StatusElement.Shock, 50f);
        Step(holder);
        // Lv2 の毎秒2。1回の量（1）は変わらず、間隔が 0.25 秒になる
        holder.TakeCorrosion(0.25f, out _).ShouldBe(1f, 0.001f);
        holder.CorrosionBoost.ShouldBe(2f);

        StatusHolder permeated = Create();
        Hit(permeated, 0, StatusElement.Corrosion, 50f);
        Run(permeated, 6f, () => KeepAt(permeated, 1, StatusElement.Freeze, 60f));
        permeated.IsActive(StatusReaction.Permeation).ShouldBeTrue();
        permeated.Slots[0].Value.ShouldBe(50f);
    }

    [Test]
    public void SpreadfireIgnoresDefence()
    {
        StatusHolder holder = Create();
        Hit(holder, 0, StatusElement.Burn, 50f);
        holder.BurnPerShot.IgnoresDefence.ShouldBeFalse();
        Hit(holder, 1, StatusElement.ArmorBreak, 50f);
        Step(holder);
        holder.BurnPerShot.ShouldBe(new StatusBurn(2f, true, Boost: 1f));
        // 両方 Lv3 の間だけ強化版になる
        RaiseToLv3(holder, 0, StatusElement.Burn);
        RaiseToLv3(holder, 1, StatusElement.ArmorBreak);
        holder.BurnPerShot.ShouldBe(new StatusBurn(6f, true, Boost: 1.5f));
    }
    #endregion 継続型

    #region 粉砕と停止
    [Test]
    public void T33_T34_ShatterWaitsForTheArmorBreakSlot()
    {
        StatusHolder holder = Create();
        DetonatePair(holder, StatusElement.ArmorBreak, StatusReaction.Shatter);
        holder.TakeShatter(0).ShouldBe(1f);
        holder.TakeShatter(null).ShouldBe(1f);
        holder.TakeShatter(2).ShouldBe(4.5f);
        holder.TakeShatter(2).ShouldBe(1f);
    }

    [Test]
    public void ShatterExpires()
    {
        StatusHolder holder = Create();
        DetonatePair(holder, StatusElement.ArmorBreak, StatusReaction.Shatter);
        Run(holder, StatusRules.Config.Reactions.Shatter.Expire + 0.1f);
        holder.TakeShatter(2).ShouldBe(1f);
    }

    [Test]
    public void T35_HaltStopsOnlyTheShootingOfBosses()
    {
        StatusHaltReaction halt = StatusRules.Config.Reactions.Halt;
        foreach (bool isBoss in new[] { false, true })
        {
            StatusHolder holder = Create(isBoss);
            DetonatePair(holder, StatusElement.Shock, StatusReaction.Halt);
            holder.CanShoot.ShouldBeFalse();
            holder.CanMove.ShouldBe(isBoss);
            holder.DamageTakenScale.ShouldBe(halt.DamageTaken);
            (holder.MoveSpeedScale > 0f).ShouldBe(isBoss);
            Run(holder, halt.Duration - 0.1f);
            holder.CanShoot.ShouldBeFalse();
            Run(holder, 0.2f);
            holder.CanShoot.ShouldBeTrue();
            holder.DamageTakenScale.ShouldBe(1f);
            holder.CanMove.ShouldBeTrue();
        }
    }

    /// <summary>
    /// SP スキルなどが、ゲージを通さずに停止・混乱させる
    /// </summary>
    [Test]
    public void StopAndControlCanBeStartedDirectly()
    {
        StatusHolder holder = Create();
        holder.Stop(2f);
        holder.Stop(1f);
        holder.StopRemaining.ShouldBe(2f);
        holder.StartControl(4f).ShouldBeTrue();
        holder.StartControl(9f).ShouldBeFalse();
        Run(holder, 3.9f);
        holder.IsConfused.ShouldBeTrue();
        Run(holder, 0.2f);
        holder.IsConfused.ShouldBeFalse();
        Create(isBoss: true).StartControl(4f).ShouldBeFalse();
    }

    /// <summary>
    /// 凍結（枠0）と相手（枠2）を Lv3 にして起爆させる
    /// </summary>
    private static void DetonatePair(StatusHolder holder, StatusElement partner, StatusReaction reaction)
    {
        List<StatusDetonation> detonations = Record(holder);
        RaiseToLv3(holder, 0, StatusElement.Freeze);
        RaiseToLv3(holder, 2, partner);
        Step(holder);
        detonations.Single().Reaction.ShouldBe(reaction);
    }
    #endregion 粉砕と停止

    [Test]
    public void LevelChangesAreReportedWithTheNumberOfSlots()
    {
        StatusHolder holder = Create();
        var changes = new List<(StatusElement, int, int, int)>();
        holder.LevelChanged += (element, from, to, count) => changes.Add((element, from, to, count));
        Hit(holder, 0, StatusElement.Burn, 10f);
        Hit(holder, 1, StatusElement.Burn, 50f);
        changes.ShouldBe(new[] { (StatusElement.Burn, 0, 1, 1), (StatusElement.Burn, 1, 2, 2) });
    }

    /// <summary>
    /// 減った分を足し、その値に保つ
    /// </summary>
    private static void KeepAt(StatusHolder holder, int slot, StatusElement element, float value)
    {
        // 感電は連続命中の補正があり、毎フレーム当てると狙った値を超えるため、減ったときだけ当てる
        if (holder.Slots[slot].Value < value - 5f || holder.Slots[slot].SinceHit > 0.9f)
        {
            Hit(holder, slot, element, Math.Max(0f, value - holder.Slots[slot].Value) / 2f);
        }
    }
}
