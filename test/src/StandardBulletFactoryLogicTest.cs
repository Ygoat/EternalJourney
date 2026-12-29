namespace EternalJourney.BulletFactory.Standard.State;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using Godot;
using Shouldly;

public class StandardBulletFactoryLogicTest : TestClass
{
    public StandardBulletFactoryLogicTest(Node testScene) : base(testScene) { }

    [Test]
    public void OmniShotComesOnceInAFixedNumberOfShots()
    {
        using var repo = new BattleRepo();
        using var logic = new StandardBulletFactoryLogic();
        logic.Set<IBattleRepo>(repo);
        var omni = new List<bool>();
        using var binding = logic.Bind();
        binding.OnOutput((in StandardBulletFactoryLogic.Output.Fire o) => omni.Add(o.OmniShot));
        logic.Start<StandardBulletFactoryState.Ready>();

        void Fire(int count, bool canOmniShot)
        {
            for (int i = 0; i < count; i++)
            {
                logic.Input(new StandardBulletFactoryLogic.Input.FireRequested(canOmniShot));
                logic.Input(new StandardBulletFactoryLogic.Input.CoolDownComplete());
            }
        }

        Fire(8, true);
        omni.ShouldAllBe(o => !o);

        omni.Clear();
        repo.ApplyResearchCard(new ResearchCard(ResearchCardType.OmniShot, ResearchRarity.Evolution));
        Fire(EvolutionCatalog.OMNI_SHOT_EVERY * 2, true);
        omni.Count(o => o).ShouldBe(2);
        omni[EvolutionCatalog.OMNI_SHOT_EVERY - 1].ShouldBeTrue();

        // 対象外の武器（爆発弾・敵の武器）では起きない
        omni.Clear();
        Fire(8, false);
        omni.ShouldAllBe(o => !o);
    }
}
