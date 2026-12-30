namespace EternalJourney.Briefing.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.App.State;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

public class BriefingLogicTest : TestClass
{
    public BriefingLogicTest(Node testScene) : base(testScene) { }

    private static readonly WeaponType[] Weapons = { WeaponType.Scatter, WeaponType.Explosion, WeaponType.Laser, WeaponType.Flame };

    private static readonly SkillType[] Skills = { SkillType.Heal, SkillType.Regen };

    private static readonly string[] Owned = { "Ship.Heavy", "Weapon.Scatter" };

    private static readonly int[] SectionCounts = { 2, 4, 3, 5 };

    private IReadOnlyList<EquipmentSlot> _items = Array.Empty<EquipmentSlot>();

    private InfoEntry? _info;

    private int _infoCount;

    private bool _visible;

    private BriefingLogic Create(AppRepo appRepo, bool hasLoadout = true)
    {
        _infoCount = 0;
        var saveRepo = new SaveRepo();
        if (hasLoadout)
        {
            saveRepo.SetLoadout(new EternalJourney.Game.Domain.GameRepo().ToLoadout() with { Weapons = Weapons, Skills = Skills });
        }
        var logic = new BriefingLogic();
        logic.Set<IAppRepo>(appRepo);
        logic.Set<ISaveRepo>(saveRepo);
        logic.Set<IProgressRepo>(TestProgress.Fresh(new ProgressData
        {
            Ship = ShipType.Heavy,
            Unlocked = Owned,
            Levels = new Dictionary<string, int> { ["Weapon.Scatter"] = 5, ["Upgrade.Hull"] = 2 },
        }));
        logic.Bind()
            .OnOutput((in BriefingLogic.Output.VisibilityChanged o) => _visible = o.Visible)
            .OnOutput((in BriefingLogic.Output.ItemsChanged o) => _items = o.Items)
            .OnOutput((in BriefingLogic.Output.SelectionChanged o) => { _info = o.Info; _infoCount++; });
        logic.Start<BriefingState.Closed>();
        return logic;
    }

    [Test]
    public void ShowsEverythingEquippedWithCurrentStats()
    {
        using var appRepo = new AppRepo();
        BriefingLogic logic = Create(appRepo);
        _visible.ShouldBeFalse();
        appRepo.RequestBriefing();
        _visible.ShouldBeTrue();

        // ステージ・船、武器4、SP＋スキル2、指揮官＋作業クルー4
        _items.GroupBy(item => item.Section).Select(group => group.Count()).ShouldBe(SectionCounts);

        // 開いたときは船の説明が出ている（500 + 重装型 250 + 船体の強化 40×2）
        _info!.Title.ShouldBe("重装型");
        _info.Stats.ShouldContain(new InfoStat("HP", "830"));
        _info.Stats.ShouldContain(new InfoStat("射撃間隔", "+15%"));

        logic.Input(new BriefingLogic.Input.ItemSelected(2));
        _info!.Title.ShouldBe("拡散弾");
        _info.Stats.ShouldContain(new InfoStat("LV", "5"));
        _info.Stats.ShouldContain(new InfoStat("威力", "0.98 x5"));
        // 同じ項目を押しても出し直さない
        logic.Input(new BriefingLogic.Input.ItemSelected(2));
        _infoCount.ShouldBe(2);
        logic.Dispose();
    }

    [Test]
    public void StartLaunchesAndBackDoesNot()
    {
        using var appRepo = new AppRepo();
        BriefingLogic logic = Create(appRepo);
        int launched = 0;
        GameEntry? asked = null;
        appRepo.LaunchRequested += entry => { launched++; asked = entry; };

        appRepo.RequestBriefing();
        logic.Input(new BriefingLogic.Input.BackPressed());
        _visible.ShouldBeFalse();
        launched.ShouldBe(0);

        appRepo.RequestBriefing();
        logic.Input(new BriefingLogic.Input.StartPressed());
        launched.ShouldBe(1);
        asked.ShouldBe(GameEntry.LastLoadout);
        _visible.ShouldBeFalse();

        // 編成し直すなら、選択画面から始める
        appRepo.RequestBriefing();
        logic.Input(new BriefingLogic.Input.ChangePressed());
        launched.ShouldBe(2);
        asked.ShouldBe(GameEntry.SelectLoadout);
        _visible.ShouldBeFalse();
        logic.Dispose();
    }

    [Test]
    public void DoesNotOpenBeforeTheFirstBattle()
    {
        using var appRepo = new AppRepo();
        BriefingLogic logic = Create(appRepo, hasLoadout: false);
        appRepo.RequestBriefing();
        _visible.ShouldBeFalse();
        logic.Dispose();
    }

    [Test]
    public void TitleStartsTheGameWithTheLastLoadout()
    {
        using var appRepo = new AppRepo();
        var app = new AppLogic();
        app.Set<IAppRepo>(appRepo);
        app.Set<ISaveRepo>(new SaveRepo());
        app.Set<IProgressRepo>(TestProgress.Fresh());
        app.Start<AppState.SplashScreen>();
        // スプラッシュ中はまだ受け付けない
        appRepo.RequestLaunch(GameEntry.LastLoadout);
        app.State.ShouldBeOfType<AppState.SplashScreen>();

        app.Input(new AppLogic.Input.SplashFinished());
        appRepo.RequestLaunch(GameEntry.LastLoadout);
        app.State.ShouldBeOfType<AppState.InGame>();
        appRepo.Entry.ShouldBe(GameEntry.LastLoadout);
        app.Dispose();
    }
}
