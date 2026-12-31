namespace EternalJourney.Codex.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Ui;
using Godot;
using Shouldly;

public class CodexLogicTest : TestClass
{
    public CodexLogicTest(Node testScene) : base(testScene) { }

    private sealed class View
    {
        public bool Visible { get; set; }
        public string Cores { get; set; } = "";
        public CodexLogic.Output.AchievementsChanged Achievements { get; set; }
        public CodexLogic.Output.EntriesChanged Entries { get; set; }
        public CodexLogic.Output.SelectionChanged Selection { get; set; }
        public CodexLogic.Output.HistoryChanged History { get; set; }
        public int Claimed { get; set; }
    }

    private static CodexLogic Create(IAppRepo appRepo, IProgressRepo progressRepo, View view, ISaveRepo? saveRepo = null)
    {
        var logic = new CodexLogic();
        logic.Set(appRepo);
        logic.Set(progressRepo);
        logic.Set(saveRepo ?? new SaveRepo());
        logic.Bind()
            .OnOutput((in CodexLogic.Output.VisibilityChanged o) => view.Visible = o.Visible)
            .OnOutput((in CodexLogic.Output.CoresChanged o) => view.Cores = o.Text)
            .OnOutput((in CodexLogic.Output.AchievementsChanged o) => view.Achievements = o)
            .OnOutput((in CodexLogic.Output.EntriesChanged o) => view.Entries = o)
            .OnOutput((in CodexLogic.Output.SelectionChanged o) => view.Selection = o)
            .OnOutput((in CodexLogic.Output.HistoryChanged o) => view.History = o)
            .OnOutput((in CodexLogic.Output.Claimed _) => view.Claimed++);
        logic.Start<CodexState.Closed>();
        return logic;
    }

    [Test]
    public void OpensOnRequestAndClosesAgain()
    {
        using var appRepo = new AppRepo();
        using ProgressRepo progress = TestProgress.Fresh();
        var view = new View();
        CodexLogic logic = Create(appRepo, progress, view);
        for (int i = 0; i < 2; i++)
        {
            view.Visible.ShouldBeFalse();
            appRepo.RequestCodex();
            view.Visible.ShouldBeTrue();
            view.Achievements.Rows.Count.ShouldBe(AchievementCatalog.All.Count);
            view.Achievements.CanClaim.ShouldBeFalse();
            logic.Input(new CodexLogic.Input.TabPressed(CodexTab.Card));
            logic.Input(new CodexLogic.Input.ClosePressed());
        }
        logic.Dispose();
    }

    [Test]
    public void ClaimingUpdatesRowsAndCores()
    {
        var saveRepo = new SaveRepo();
        saveRepo.RecordBattle(new BattleResult(100, 60f, 230, 0, 1));
        using var appRepo = new AppRepo();
        using var progress = new ProgressRepo(saveRepo, appRepo);
        var view = new View();
        CodexLogic logic = Create(appRepo, progress, view);

        appRepo.RequestCodex();
        view.Achievements.Count.ShouldBe($"達成 1 / {AchievementCatalog.All.Count}");
        view.Achievements.CanClaim.ShouldBeTrue();
        // 受け取れるものが先頭に来る
        view.Achievements.Rows[0].Look.ShouldBe(AchievementLook.Claimable);
        view.Achievements.Rows[0].Progress.ShouldBe("100 / 100");
        view.Achievements.Rows.First(row => row.Name == "掃討者").Progress.ShouldBe("230 / 1,000");
        view.Achievements.Rows.First(row => row.Name == "粘り強い船").Progress.ShouldBe("01:00 / 05:00");

        logic.Input(new CodexLogic.Input.ClaimPressed());
        logic.Input(new CodexLogic.Input.ClaimPressed());
        view.Claimed.ShouldBe(1);
        view.Cores.ShouldBe("20");
        view.Achievements.Rows[^1].Look.ShouldBe(AchievementLook.Claimed);
        logic.Dispose();
    }

    [Test]
    public void UnknownEntriesShowOnlyShadowAndHint()
    {
        using var appRepo = new AppRepo();
        using ProgressRepo progress = TestProgress.Fresh(new ProgressData
        {
            Codex = new Dictionary<string, int> { ["Enemy.Normal"] = 12, ["Boss.Flagship"] = 0 },
        });
        var view = new View();
        CodexLogic logic = Create(appRepo, progress, view);
        appRepo.RequestCodex();

        logic.Input(new CodexLogic.Input.TabPressed(CodexTab.Enemy));
        view.Entries.Count.ShouldBe($"発見 1 / {System.Enum.GetValues<EternalJourney.Cores.Models.Enemy.EnemyKind>().Length}");
        view.Entries.Items[0].ShouldBe(new CodexLogic.EntryView("斥候機", "res://assets/pixel/ui/enemy_normal.png", true));
        view.Entries.Items[1].Label.ShouldBe(CodexLogic.UNKNOWN);
        view.Selection.Selected.ShouldBe(CodexLogic.NO_SELECTION);

        logic.Input(new CodexLogic.Input.ItemPressed(0));
        view.Selection.Infos[0].Title.ShouldBe("斥候機");
        view.Selection.Infos[0].Stats[0].Value.ShouldBe("12");
        logic.Input(new CodexLogic.Input.ItemPressed(1));
        view.Selection.Infos[0].Title.ShouldBe(CodexLogic.UNKNOWN);
        view.Selection.Infos[0].IconPath.ShouldBe("");
        view.Selection.Infos[0].Body.ShouldContain("脅威 LV");

        // 図鑑どうしの切り替えでも一覧が入れ替わる
        logic.Input(new CodexLogic.Input.TabPressed(CodexTab.Boss));
        view.Entries.Tab.ShouldBe(CodexTab.Boss);
        view.Entries.Large.ShouldBeTrue();
        view.Entries.Items.Count(item => item.Known).ShouldBe(1);
        view.Selection.Selected.ShouldBe(CodexLogic.NO_SELECTION);
        logic.Input(new CodexLogic.Input.TabPressed(CodexTab.Weapon));
        view.Entries.Count.ShouldBe($"発見 3 / {WeaponCatalog.All.Count}");
        logic.Dispose();
    }

    /// <summary>
    /// 戦歴は新しい順に並び、選ぶと構成と与ダメージの内訳が出る
    /// </summary>
    [Test]
    public void HistoryShowsRecentBattlesAndTheirDetails()
    {
        var saveRepo = new SaveRepo();
        saveRepo.SetLoadout(new Loadout
        {
            Skills = new[] { SkillType.Salvage },
            SpSkill = SpSkillType.Dominate,
            Weapons = new[] { WeaponType.Normal, WeaponType.Laser, WeaponType.Flame, WeaponType.Normal },
            CommanderId = 1,
            WorkerIds = new[] { 11, 12, 14, 15 },
        });
        saveRepo.RecordBattle(new BattleResult(25000, 754f, 300, 2, 9, Sunk: true, Damage: new DamageReport(
            new[] { new DamageShare("レーザー", "", 750f, true), new DamageShare("燃焼", "", 250f, false) }, 7, 100f), MaxDamage: 4200f, MaxDps: 96.6f));
        saveRepo.RecordBattle(new BattleResult(800, 65f, 12, 0, 2, StageId.Nebula));
        using var appRepo = new AppRepo();
        using var progress = new ProgressRepo(saveRepo, appRepo);
        var view = new View();
        CodexLogic logic = Create(appRepo, progress, view, saveRepo);
        appRepo.RequestCodex();

        logic.Input(new CodexLogic.Input.TabPressed(CodexTab.History));
        view.History.Count.ShouldBe("最近のバトル 2 / 10");
        view.History.Rows[0].Stage.ShouldBe(StageCatalog.Get(StageId.Nebula).Name);
        view.History.Rows[0].Best.ShouldBeFalse();
        view.History.Rows[1].Score.ShouldBe("25.0K");
        view.History.Rows[1].Detail.ShouldBe("12:34   Threat LV 9");
        view.History.Rows[1].Best.ShouldBeTrue();
        view.Selection.Selected.ShouldBe(CodexLogic.NO_SELECTION);

        logic.Input(new CodexLogic.Input.ItemPressed(1));
        view.Selection.Selected.ShouldBe(1);
        view.Selection.Infos.Count.ShouldBe(2);
        view.Selection.Infos[0].Tag.ShouldBe("撃墜");
        view.Selection.Infos[0].Body.ShouldContain("武器: ");
        view.Selection.Infos[0].Stats.ShouldContain(new InfoStat("最大DMG", "4,200/分"));
        view.Selection.Infos[0].Stats.ShouldContain(new InfoStat("最大DPS", "97"));
        view.Selection.Infos[1].Stats.ShouldBe(new[] { new InfoStat("レーザー", "75%"), new InfoStat("燃焼", "25%") });
        // 与ダメージがなければ、内訳は出さない
        logic.Input(new CodexLogic.Input.ItemPressed(0));
        view.Selection.Infos.Count.ShouldBe(1);
        view.Selection.Infos[0].Tag.ShouldBe("帰還");
        // 最大値を測る前の古い記録では、最大値を出さない
        view.Selection.Infos[0].Stats.ShouldNotContain(stat => stat.Label.StartsWith("最大"));
        logic.Input(new CodexLogic.Input.ItemPressed(2));
        view.Selection.Selected.ShouldBe(0);

        // ほかのタブと行き来できる
        logic.Input(new CodexLogic.Input.TabPressed(CodexTab.Boss));
        view.Entries.Tab.ShouldBe(CodexTab.Boss);
        logic.Input(new CodexLogic.Input.TabPressed(CodexTab.History));
        logic.State.ShouldBeOfType<CodexState.History>();
        logic.Input(new CodexLogic.Input.TabPressed(CodexTab.Achievement));
        logic.State.ShouldBeOfType<CodexState.Achievements>();
        logic.Dispose();
    }

    [Test]
    public void EmptyHistoryShowsOnlyTheGuide()
    {
        using var appRepo = new AppRepo();
        using ProgressRepo progress = TestProgress.Fresh();
        var view = new View();
        CodexLogic logic = Create(appRepo, progress, view);
        appRepo.RequestCodex();
        logic.Input(new CodexLogic.Input.TabPressed(CodexTab.History));
        view.History.Rows.ShouldBeEmpty();
        view.Selection.Infos.Single().Body.ShouldContain("まだ記録がない");
        logic.Input(new CodexLogic.Input.ItemPressed(0));
        view.Selection.Selected.ShouldBe(CodexLogic.NO_SELECTION);
        logic.Dispose();
    }
}
