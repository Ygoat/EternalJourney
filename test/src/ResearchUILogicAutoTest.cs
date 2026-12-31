namespace EternalJourney.ResearchUI.State;

using System;
using System.Collections.Generic;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class ResearchUILogicAutoTest : TestClass
{
    public ResearchUILogicAutoTest(Node testScene) : base(testScene) { }

    private static readonly WeaponType[] Weapons = { WeaponType.Normal, WeaponType.Laser, WeaponType.Explosion, WeaponType.Flame };

    private static readonly SkillType[] Skills = { SkillType.Regenerate, SkillType.PowerShot };

    private static ResearchUILogic Create(BattleRepo repo, ResearchPolicy policy = ResearchPolicy.Balanced)
    {
        var gameRepo = new GameRepo();
        gameRepo.SetSelectedWeapons(Weapons);
        gameRepo.SetSelectedSkills(Skills);
        var saveRepo = new SaveRepo();
        saveRepo.SetSettings(saveRepo.Settings with { ResearchPolicy = policy });
        var logic = new ResearchUILogic();
        logic.Set<IBattleRepo>(repo);
        logic.Set<IAppRepo>(new AppRepo());
        logic.Set<IGameRepo>(gameRepo);
        logic.Set<ISaveRepo>(saveRepo);
        // 最初の研究は溜め 1.0秒・選ぶまで 0.5秒、2回目からは 0.1秒・0.2秒
        logic.Set(new ResearchUILogic.Settings(5, new ResearchUILogic.Pace(1f, 0.5f), new ResearchUILogic.Pace(0.1f, 0.2f)));
        logic.Set(new Random(21));
        return logic;
    }

    private static void StartResearch(BattleRepo repo)
    {
        repo.AddScrap(repo.ResearchCost.Value);
        repo.TryStartResearch().ShouldBeTrue();
    }

    [Test]
    public void AutoModePicksBestCardForLoadoutAfterDelay()
    {
        using var repo = new BattleRepo();
        ResearchUILogic logic = Create(repo);
        IReadOnlyList<ResearchUILogic.CardView> shown = Array.Empty<ResearchUILogic.CardView>();
        using var binding = logic.Bind();
        int picked = -1;
        binding
            .OnOutput((in ResearchUILogic.Output.CardsShown o) => shown = o.Cards)
            .OnOutput((in ResearchUILogic.Output.CardPicked o) => picked = o.Index);
        logic.Start<ResearchUIState.Hidden>();

        repo.SetAutoMode(true);
        StartResearch(repo);
        logic.Input(new ResearchUILogic.Input.Process(1.1));
        IReadOnlyList<ResearchCard> cards = logic.Get<ResearchUIState.Choosing>().Cards;
        int best = ResearchCardPicker.BestIndex(cards, new ResearchContext(Weapons, Skills, default, repo.Research.Value));
        logic.State.ShouldBeOfType<ResearchUIState.Choosing>();

        // 待ち時間の前は選ばない
        logic.Input(new ResearchUILogic.Input.Process(0.3));
        logic.State.ShouldBeOfType<ResearchUIState.Choosing>();

        logic.Input(new ResearchUILogic.Input.Process(0.3));
        logic.State.ShouldBeOfType<ResearchUIState.Picked>();
        picked.ShouldBe(best);
        repo.AcquiredCards.Value.Count.ShouldBe(1);
        // 選んだカードを確かめられるよう、しばらく戦闘を止めておく
        logic.Input(new ResearchUILogic.Input.Process(ResearchUILogic.PICKED_SHOW_TIME - 0.1f));
        logic.State.ShouldBeOfType<ResearchUIState.Picked>();
        repo.Paused.Value.ShouldBeTrue();
        logic.Input(new ResearchUILogic.Input.Process(0.2));
        logic.State.ShouldBeOfType<ResearchUIState.Hidden>();
        repo.Paused.Value.ShouldBeFalse();
        repo.AcquiredCards.Value.Count.ShouldBe(1);
        repo.AcquiredCards.Value[0].Type.ShouldBe(cards[best].Type);
        shown.Count.ShouldBe(5);
        logic.Dispose();
    }

    [Test]
    public void ResearchIsFasterFromSecondTime()
    {
        using var repo = new BattleRepo();
        ResearchUILogic logic = Create(repo);
        var quick = new List<bool>();
        using var binding = logic.Bind();
        binding.OnOutput((in ResearchUILogic.Output.CardsShown o) => quick.Add(o.Quick));
        logic.Start<ResearchUIState.Hidden>();

        StartResearch(repo);
        logic.Input(new ResearchUILogic.Input.Process(0.5));
        logic.State.ShouldBeOfType<ResearchUIState.Researching>();
        logic.Input(new ResearchUILogic.Input.Process(0.6));
        logic.State.ShouldBeOfType<ResearchUIState.Choosing>();
        logic.Input(new ResearchUILogic.Input.CardSelected(0));

        StartResearch(repo);
        logic.Input(new ResearchUILogic.Input.Process(0.15));
        logic.State.ShouldBeOfType<ResearchUIState.Choosing>();
        // 2回目も選ぶまで戦闘は止まっている
        repo.Paused.Value.ShouldBeTrue();
        repo.SetAutoMode(true);
        logic.Input(new ResearchUILogic.Input.Process(0.25));
        logic.State.ShouldBeOfType<ResearchUIState.Picked>();
        // 確かめている間にタップすると、待たずに再開する
        logic.Input(new ResearchUILogic.Input.Skip());
        logic.State.ShouldBeOfType<ResearchUIState.Hidden>();
        quick.Count.ShouldBe(2);
        quick[0].ShouldBeFalse();
        quick[1].ShouldBeTrue();
        logic.Dispose();
    }

    [Test]
    public void ManualModeWaitsForSelection()
    {
        using var repo = new BattleRepo();
        ResearchUILogic logic = Create(repo);
        logic.Start<ResearchUIState.Hidden>();

        StartResearch(repo);
        logic.Input(new ResearchUILogic.Input.Process(1.1));
        logic.Input(new ResearchUILogic.Input.Process(5.0));

        logic.State.ShouldBeOfType<ResearchUIState.Choosing>();
        repo.AcquiredCards.Value.Count.ShouldBe(0);
        logic.Dispose();
    }
}
