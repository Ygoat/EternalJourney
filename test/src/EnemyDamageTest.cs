namespace EternalJourney.Cores.Models.Enemy;

using Chickensoft.GoDotTest;
using Godot;
using Shouldly;

public class EnemyDamageTest : TestClass
{
    public EnemyDamageTest(Node testScene) : base(testScene) { }

    [Test]
    public void StageFollowsRemainingDurability()
    {
        EnemyDamage.StageOf(100f, 100f).ShouldBe(EnemyDamageStage.Intact);
        EnemyDamage.StageOf(70f, 100f).ShouldBe(EnemyDamageStage.Intact);
        EnemyDamage.StageOf(60f, 100f).ShouldBe(EnemyDamageStage.Cracked);
        EnemyDamage.StageOf(34f, 100f).ShouldBe(EnemyDamageStage.Cracked);
        EnemyDamage.StageOf(30f, 100f).ShouldBe(EnemyDamageStage.Critical);
        EnemyDamage.StageOf(0f, 100f).ShouldBe(EnemyDamageStage.Critical);
        EnemyDamage.StageOf(10f, 0f).ShouldBe(EnemyDamageStage.Critical);
    }
}
