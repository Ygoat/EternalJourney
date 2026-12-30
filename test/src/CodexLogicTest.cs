namespace EternalJourney.Codex.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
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
        public int Claimed { get; set; }
    }

    private static CodexLogic Create(IAppRepo appRepo, IProgressRepo progressRepo, View view)
    {
        var logic = new CodexLogic();
        logic.Set(appRepo);
        logic.Set(progressRepo);
        logic.Bind()
            .OnOutput((in CodexLogic.Output.VisibilityChanged o) => view.Visible = o.Visible)
            .OnOutput((in CodexLogic.Output.CoresChanged o) => view.Cores = o.Text)
            .OnOutput((in CodexLogic.Output.AchievementsChanged o) => view.Achievements = o)
            .OnOutput((in CodexLogic.Output.EntriesChanged o) => view.Entries = o)
            .OnOutput((in CodexLogic.Output.SelectionChanged o) => view.Selection = o)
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
        view.Selection.Info.Title.ShouldBe("斥候機");
        view.Selection.Info.Stats[0].Value.ShouldBe("12");
        logic.Input(new CodexLogic.Input.ItemPressed(1));
        view.Selection.Info.Title.ShouldBe(CodexLogic.UNKNOWN);
        view.Selection.Info.IconPath.ShouldBe("");
        view.Selection.Info.Body.ShouldContain("脅威 LV");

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
}
