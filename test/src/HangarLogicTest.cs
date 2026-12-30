namespace EternalJourney.Hangar.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Ui;
using Godot;
using Shouldly;

public class HangarLogicTest : TestClass
{
    public HangarLogicTest(Node testScene) : base(testScene) { }

    private sealed class View
    {
        public bool Visible { get; set; }
        public IReadOnlyList<BuildSlotView> Builds { get; set; } = Array.Empty<BuildSlotView>();
        public string Clear { get; set; } = "";
        public string Cores { get; set; } = "";
        public HangarLogic.Output.ItemsChanged Items { get; set; }
        public HangarLogic.Output.SelectionChanged Selection { get; set; }
    }

    private static HangarLogic Create(IAppRepo appRepo, IProgressRepo progressRepo, View view, SaveRepo? saveRepo = null)
    {
        var logic = new HangarLogic();
        logic.Set(appRepo);
        logic.Set(progressRepo);
        logic.Set<ISaveRepo>(saveRepo ?? new SaveRepo());
        logic.Bind()
            .OnOutput((in HangarLogic.Output.BuildsShown o) => view.Builds = o.Builds)
            .OnOutput((in HangarLogic.Output.ClearChanged o) => view.Clear = o.Text)
            .OnOutput((in HangarLogic.Output.VisibilityChanged o) => view.Visible = o.Visible)
            .OnOutput((in HangarLogic.Output.CoresChanged o) => view.Cores = o.Text)
            .OnOutput((in HangarLogic.Output.ItemsChanged o) => view.Items = o)
            .OnOutput((in HangarLogic.Output.SelectionChanged o) => view.Selection = o);
        logic.Start<HangarState.Closed>();
        return logic;
    }

    private static int IndexOf(HangarTab tab, string id) =>
        HangarLogic.ItemsOf(tab).Select((item, i) => (item, i)).First(pair => pair.item.Id == id).i;

    [Test]
    public void OpensOnRequestAndTellsWhenClosed()
    {
        using var appRepo = new AppRepo();
        using ProgressRepo progress = TestProgress.Fresh();
        var view = new View();
        HangarLogic logic = Create(appRepo, progress, view);
        int closed = 0;
        appRepo.HangarClosed += () => closed++;
        view.Visible.ShouldBeFalse();

        for (int i = 1; i <= 2; i++)
        {
            appRepo.RequestHangar();
            view.Visible.ShouldBeTrue();
            logic.Input(new HangarLogic.Input.ClosePressed());
            view.Visible.ShouldBeFalse();
            closed.ShouldBe(i);
        }
        logic.Dispose();
    }

    [Test]
    public void BuysUnlockThenUpgradeAndShowsTheRest()
    {
        using var appRepo = new AppRepo();
        using ProgressRepo progress = TestProgress.Fresh(new ProgressData { Cores = ProgressCatalog.Find("Weapon.Cold")!.UnlockPrice + 20 });
        var view = new View();
        HangarLogic logic = Create(appRepo, progress, view);
        appRepo.RequestHangar();
        logic.Input(new HangarLogic.Input.TabPressed(HangarTab.Weapon));
        int cold = IndexOf(HangarTab.Weapon, "Weapon.Cold");
        view.Items.Items[cold].Locked.ShouldBeTrue();

        logic.Input(new HangarLogic.Input.ItemPressed(cold));
        view.Selection.CanAct.ShouldBeTrue();
        view.Selection.ActionText.ShouldContain("解放");
        logic.Input(new HangarLogic.Input.ActionPressed());

        view.Items.Items[cold].Locked.ShouldBeFalse();
        view.Items.Items[cold].Label.ShouldContain("LV 0");
        view.Cores.ShouldBe("20");
        // 選択は残り、次に買う強化の値段と足りない数が出る
        view.Selection.Selected.ShouldBe(cold);
        view.Selection.CanAct.ShouldBeFalse();
        view.Selection.ActionText.ShouldBe("強化 25（あと 5）");
        logic.Input(new HangarLogic.Input.ActionPressed());
        progress.Progress.Value.Cores.ShouldBe(20);
        logic.Dispose();
    }

    [Test]
    public void OwnedShipCanBeBoarded()
    {
        using var appRepo = new AppRepo();
        using ProgressRepo progress = TestProgress.Fresh(new ProgressData { Cores = 600 }.Buy("Ship.Heavy"));
        var view = new View();
        HangarLogic logic = Create(appRepo, progress, view);
        appRepo.RequestHangar();
        int heavy = IndexOf(HangarTab.Ship, "Ship.Heavy");

        logic.Input(new HangarLogic.Input.ItemPressed(heavy));
        view.Selection.ActionText.ShouldBe("乗り換える");
        logic.Input(new HangarLogic.Input.ActionPressed());

        progress.Ship.Type.ShouldBe(ShipType.Heavy);
        view.Items.Items[heavy].Label.ShouldContain("搭乗中");
        view.Selection.CanAct.ShouldBeFalse();
        logic.Dispose();
    }

    [Test]
    public void EveryItemCanBeDescribedInEveryTab()
    {
        var empty = new ProgressData();
        ProgressData full = ProgressCatalog.All.Aggregate(
            new ProgressData { Cores = 100_000_000 },
            (data, item) => Enumerable.Range(0, 11).Aggregate(data, (d, _) => d.Buy(item.Id)));
        foreach (HangarTab tab in Enum.GetValues<HangarTab>().Where(tab => tab != HangarTab.Build))
        {
            HangarLogic.ItemsOf(tab).Count.ShouldBeGreaterThan(0);
            foreach (ProgressItem item in HangarLogic.ItemsOf(tab))
            {
                foreach (ProgressData data in new[] { empty, full })
                {
                    HangarLogic.Describe(item, data).Body.ShouldNotBeNullOrEmpty();
                    HangarLogic.ActionOf(item, data).Text.ShouldNotBeNullOrEmpty();
                    HangarLogic.ToView(item, data, tab).Label.ShouldContain(item.Name);
                }
                full.PriceOf(item.Id).ShouldBeNull();
            }
        }
    }

    /// <summary>
    /// ビルドのタブでは、枠を選んで編成を開き、消すときは一度確かめる
    /// </summary>
    [Test]
    public void BuildsAreEditedAndClearedAfterAsking()
    {
        using var appRepo = new AppRepo();
        using ProgressRepo progress = TestProgress.Fresh();
        var saveRepo = new SaveRepo();
        var view = new View();
        HangarLogic logic = Create(appRepo, progress, view, saveRepo);
        int? edited = null;
        appRepo.BuildEditRequested += slot => edited = slot;
        appRepo.RequestHangar();
        logic.Input(new HangarLogic.Input.TabPressed(HangarTab.Build));
        view.Builds.Count.ShouldBe(BuildSlots.COUNT);
        view.Builds.ShouldAllBe(build => build.Empty);

        logic.Input(new HangarLogic.Input.ItemPressed(9));
        view.Selection.ActionText.ShouldBe("編成する");
        view.Clear.ShouldBeEmpty();
        logic.Input(new HangarLogic.Input.ActionPressed());
        edited.ShouldBe(9);
        // 編成が終わると、枠の中身が替わる
        saveRepo.SetBuild(9, new EternalJourney.Game.Domain.GameRepo().ToLoadout());
        view.Builds[9].Empty.ShouldBeFalse();
        view.Selection.ActionText.ShouldBe("編成し直す");

        logic.Input(new HangarLogic.Input.ClearPressed());
        view.Clear.ShouldBe("本当に消す");
        logic.Input(new HangarLogic.Input.ActionPressed());
        saveRepo.Builds[9].ShouldNotBeNull();
        logic.Input(new HangarLogic.Input.ClearPressed());
        logic.Input(new HangarLogic.Input.ClearPressed());
        saveRepo.Builds[9].ShouldBeNull();
        view.Builds[9].Empty.ShouldBeTrue();
        view.Selection.Selected.ShouldBe(9);

        // ほかのタブへ移ると、消すボタンは残らない
        logic.Input(new HangarLogic.Input.TabPressed(HangarTab.Weapon));
        view.Items.Tab.ShouldBe(HangarTab.Weapon);
        view.Clear.ShouldBeEmpty();
        logic.Input(new HangarLogic.Input.TabPressed(HangarTab.Build));
        logic.Input(new HangarLogic.Input.ClosePressed());
        view.Visible.ShouldBeFalse();
        // 開き直すと、最初のタブから
        appRepo.RequestHangar();
        view.Items.Tab.ShouldBe(HangarTab.Ship);
        logic.Dispose();
    }
}
