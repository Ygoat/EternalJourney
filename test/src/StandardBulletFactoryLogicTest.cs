namespace EternalJourney.BulletFactory.Standard.State;

using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using Godot;
using Shouldly;

public class StandardBulletFactoryLogicTest : TestClass
{
    public StandardBulletFactoryLogicTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 待ち時間の間は撃たない。船の武器の射撃には、敵の状態異常の影響が付かない
    /// </summary>
    [Test]
    public void FiresOncePerCoolDown()
    {
        using var repo = new BattleRepo();
        using var logic = new StandardBulletFactoryLogic();
        logic.Set<IBattleRepo>(repo);
        int fired = 0;
        var intervals = new List<float>();
        using var binding = logic.Bind();
        binding.OnOutput((in StandardBulletFactoryLogic.Output.Fire o) =>
        {
            o.Shot.ShouldBeNull();
            fired++;
        });
        binding.OnOutput((in StandardBulletFactoryLogic.Output.StartCoolDown o) => intervals.Add(o.IntervalScale));
        logic.Start<StandardBulletFactoryState.Ready>();

        logic.Input(new StandardBulletFactoryLogic.Input.FireRequested());
        logic.Input(new StandardBulletFactoryLogic.Input.FireRequested());
        fired.ShouldBe(1);
        logic.Input(new StandardBulletFactoryLogic.Input.CoolDownComplete());
        logic.Input(new StandardBulletFactoryLogic.Input.FireRequested());
        fired.ShouldBe(2);
        intervals.ShouldAllBe(scale => scale == 1f);
    }
}
