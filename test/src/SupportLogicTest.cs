namespace EternalJourney.Support;

using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Game.Domain;
using EternalJourney.Support.Base.State;
using EternalJourney.Support.Companion.State;
using Godot;
using Shouldly;

/// <summary>
/// 船のまわりに出る援護（スキル）と、付き従う味方（研究）
/// </summary>
public class SupportLogicTest : TestClass
{
    public SupportLogicTest(Node testScene) : base(testScene) { }

    private int _attacks;
    private int _begun;
    private int _ended;
    private int _prepared;

    private AssistLogic Create(BattleRepo repo, AssistSpec spec, params SkillType[] skills)
    {
        _attacks = _begun = _ended = _prepared = 0;
        var gameRepo = new GameRepo();
        gameRepo.SetSelectedSkills(skills);
        var logic = new AssistLogic();
        logic.Set<IBattleRepo>(repo);
        logic.Set<IGameRepo>(gameRepo);
        logic.Set(spec);
        var binding = logic.Bind();
        binding.OnOutput((in AssistLogic.Output.Attacked _) => _attacks++);
        binding.OnOutput((in AssistLogic.Output.Begun _) => _begun++);
        binding.OnOutput((in AssistLogic.Output.Ended _) => _ended++);
        binding.OnOutput((in AssistLogic.Output.Prepared _) => _prepared++);
        logic.Start<AssistState.Idle>();
        return logic;
    }

    private static void Run(AssistLogic logic, float seconds)
    {
        for (int i = 0; i < Mathf.RoundToInt(seconds * 60f); i++)
        {
            logic.Input(new AssistLogic.Input.Process(1f / 60f));
        }
    }

    [Test]
    public void AttacksAtItsIntervalUntilTheTimeIsUp()
    {
        using var repo = new BattleRepo();
        AssistLogic logic = Create(repo, AssistCatalog.Salvo, SkillType.Salvo);
        repo.NotifyBattleStarted();
        _prepared.ShouldBe(1);
        // ほかのスキルの援護では始まらない
        repo.StartAssist(SkillType.Bombard, 6f);
        logic.State.ShouldBeOfType<AssistState.Idle>();

        repo.StartAssist(SkillType.Salvo, 6f);
        Run(logic, 6.1f);
        _attacks.ShouldBe(12);
        _ended.ShouldBe(1);
        logic.State.ShouldBeOfType<AssistState.Idle>();
        logic.Dispose();
    }

    [Test]
    public void StartingAgainRestartsAndSinkingEndsIt()
    {
        using var repo = new BattleRepo();
        AssistLogic logic = Create(repo, AssistCatalog.Bombard);
        repo.NotifyBattleStarted();
        _prepared.ShouldBe(0);
        repo.StartAssist(SkillType.Bombard, 6f);
        Run(logic, 5f);
        repo.StartAssist(SkillType.Bombard, 6f);
        (_begun, _ended).ShouldBe((2, 1));
        Run(logic, 5f);
        logic.State.ShouldBeOfType<AssistState.Running>();
        repo.SinkShip();
        logic.State.ShouldBeOfType<AssistState.Idle>();
        _ended.ShouldBe(2);
        logic.Dispose();
    }

    [Test]
    public void RetaliationFollowsTheHitsButNotTooOften()
    {
        using var repo = new BattleRepo();
        AssistLogic logic = Create(repo, AssistCatalog.Retaliate);
        repo.NotifyShipStruck();
        repo.StartAssist(SkillType.Retaliate, 8f);
        Run(logic, 1f);
        _attacks.ShouldBe(0);
        repo.NotifyShipStruck();
        repo.NotifyShipStruck();
        _attacks.ShouldBe(1);
        Run(logic, AssistCatalog.Retaliate.Interval + 0.05f);
        repo.NotifyShipStruck();
        _attacks.ShouldBe(2);
        logic.Dispose();
    }

    /// <summary>
    /// 護衛機・刃輪は、カードを取ると現れて攻撃を続け、重ねるほど強くなり、船が沈むといなくなる
    /// </summary>
    [Test]
    public void CompanionsJoinWithTheirCard()
    {
        foreach (ResearchCardType type in new[] { ResearchCardType.Escort, ResearchCardType.BladeRing })
        {
            using var repo = new BattleRepo();
            var logic = new CompanionLogic();
            logic.Set<IBattleRepo>(repo);
            logic.Set(new CompanionLogic.Settings(
                bonus => type == ResearchCardType.Escort ? bonus.EscortAtk : bonus.BladeAtk, 0.4f));
            bool present = true;
            float atk = 0f;
            int attacks = 0;
            var binding = logic.Bind();
            binding.OnOutput((in CompanionLogic.Output.PresenceChanged o) => present = o.Present);
            binding.OnOutput((in CompanionLogic.Output.Attacked o) =>
            {
                atk = o.Atk;
                attacks++;
            });
            logic.Start<CompanionState.Absent>();
            present.ShouldBeFalse();

            repo.ApplyResearchCard(new ResearchCard(type, ResearchRarity.Rare));
            present.ShouldBeTrue();
            for (int i = 0; i < 120; i++)
            {
                logic.Input(new CompanionLogic.Input.Process(1f / 60f));
            }
            attacks.ShouldBeInRange(5, 6);
            float first = atk;
            repo.ApplyResearchCard(new ResearchCard(type, ResearchRarity.Rare));
            for (int i = 0; i < 30; i++)
            {
                logic.Input(new CompanionLogic.Input.Process(1f / 60f));
            }
            atk.ShouldBe(first * 2f, 0.001f);

            repo.SinkShip();
            present.ShouldBeFalse();
            logic.Dispose();
        }
    }

    [Test]
    public void SweepPassesEachDirectionOncePerTurn()
    {
        const int steps = 90;
        foreach (float target in new[] { 0.01f, 1.5f, 3.14f, -2f, 6.2f })
        {
            float step = Mathf.Tau / steps;
            Enumerable.Range(0, steps).Count(i => AssistCatalog.Passed(i * step, (i + 1) * step, target)).ShouldBe(1);
        }
    }

    [Test]
    public void BombsAimAtTheCrowd()
    {
        AssistCatalog.DensestIndex(new[] { (0f, 0f), (500f, 0f), (520f, 10f), (540f, 0f) }, 30f).ShouldBe(2);
        AssistCatalog.DensestIndex(System.Array.Empty<(float, float)>(), 30f).ShouldBe(-1);
    }
}
