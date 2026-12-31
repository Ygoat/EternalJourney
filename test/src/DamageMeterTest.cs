namespace EternalJourney.Battle.Domain;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class DamageMeterTest : TestClass
{
    public DamageMeterTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 1分間積み上げ、1分ごとにボーナスを出して 0 から積み上げ直す
    /// </summary>
    [Test]
    public void DamagePilesUpForAMinuteAndStartsOver()
    {
        var meter = new DamageMeter();
        meter.Add(300f);
        meter.Advance(30f).ShouldBeNull();
        meter.Add(700f);
        meter.Total.ShouldBe(1000f);
        meter.Advance(29.5f).ShouldBeNull();
        meter.Total.ShouldBe(1000f);

        meter.Advance(0.5f).ShouldBe(new DamageBonus(1000f, DamageMeter.BonusOf(1000f)));
        meter.Total.ShouldBe(0f);

        // 前の1分のダメージは持ち越さない
        meter.Add(50f);
        meter.Advance(59f).ShouldBeNull();
        meter.Advance(1f).ShouldBe(new DamageBonus(50f, DamageMeter.BonusOf(50f)));
    }

    /// <summary>
    /// DPS は直近の数秒間の平均で、攻撃をやめると 0 に戻る
    /// </summary>
    [Test]
    public void DpsFollowsTheLastSeconds()
    {
        var meter = new DamageMeter();
        Fight(meter, 40f, 5f);
        meter.Dps.ShouldBe(40f, 2f);

        Fight(meter, 200f, DamageMeter.DPS_WINDOW + 0.5f);
        meter.Dps.ShouldBe(200f, 10f);

        Fight(meter, 0f, DamageMeter.DPS_WINDOW + 0.5f);
        meter.Dps.ShouldBe(0f);
    }

    /// <summary>
    /// 最大値は、1分が過ぎても、攻撃が弱まっても残る。途中の1分間も数える
    /// </summary>
    [Test]
    public void KeepsTheBestMinuteAndTheBestDps()
    {
        var meter = new DamageMeter();
        Fight(meter, 100f, 10f);
        meter.MaxTotal.ShouldBe(1000f, 1f);
        Fight(meter, 0f, 51f);
        meter.Total.ShouldBe(0f);
        meter.MaxTotal.ShouldBe(1000f, 1f);
        meter.MaxDps.ShouldBe(100f, 5f);

        Fight(meter, 60f, 10f);
        meter.MaxTotal.ShouldBe(1000f, 1f);
        Fight(meter, 60f, 10f);
        meter.MaxTotal.ShouldBe(1200f, 2f);
        meter.MaxDps.ShouldBe(100f, 5f);
    }

    /// <summary>
    /// 毎フレーム同じだけ与えながら時間を進める
    /// </summary>
    private static void Fight(DamageMeter meter, float dps, float seconds)
    {
        const float FRAME = 1f / 60f;
        for (int i = 0; i < Mathf.RoundToInt(seconds / FRAME); i++)
        {
            meter.Add(dps * FRAME);
            meter.Advance(FRAME);
        }
    }

    [Test]
    public void BonusGrowsWithDamage()
    {
        DamageMeter.BonusOf(0f).ShouldBe(0);
        DamageMeter.BonusOf(-5f).ShouldBe(0);
        DamageMeter.BonusOf(5000f).ShouldBe(Mathf.RoundToInt(5000f * DamageMeter.SCORE_PER_DAMAGE));
    }

    /// <summary>
    /// リポジトリはボーナスをスコアに足してから知らせる
    /// </summary>
    [Test]
    public void RepoAddsTheBonusToTheScore()
    {
        using var repo = new BattleRepo();
        var bonuses = new List<(DamageBonus Bonus, int Score)>();
        repo.DamageBonusEarned += bonus => bonuses.Add((bonus, repo.Score.Value));

        repo.ScoreCountUp(100);
        repo.AdvanceDamageMeter(DamageMeter.INTERVAL - 1f);
        bonuses.ShouldBeEmpty();
        repo.AdvanceDamageMeter(1f);

        (DamageBonus Bonus, int Score) paid = bonuses.ShouldHaveSingleItem();
        paid.Score.ShouldBe(100 + paid.Bonus.Score);
        repo.MinuteDamage.ShouldBe(0f);
    }
}
