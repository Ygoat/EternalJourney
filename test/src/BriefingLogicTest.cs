namespace EternalJourney.Briefing.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.App.State;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

public class BriefingLogicTest : TestClass
{
    public BriefingLogicTest(Node testScene) : base(testScene) { }

    private static readonly WeaponType[] Weapons = { WeaponType.Scatter, WeaponType.Explosion, WeaponType.Laser, WeaponType.Flame };

    private static readonly SkillType[] Skills = { SkillType.PowerShot, SkillType.Regenerate };

    private static readonly string[] Owned = { "Ship.Heavy", "Weapon.Scatter" };

    private static readonly int[] SectionCounts = { 2, 4, 3, 5 };

    private IReadOnlyList<EquipmentSlot> _items = Array.Empty<EquipmentSlot>();

    private InfoEntry? _info;

    private int _infoCount;

    private bool _visible;

    private bool _choosing;

    private IReadOnlyList<BuildSlotView> _builds = Array.Empty<BuildSlotView>();

    private BriefingLogic.Output.BuildSelectionChanged _choice;

    private SaveRepo _saveRepo = default!;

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
        _saveRepo = saveRepo;
        logic.Set<ISaveRepo>(saveRepo);
        logic.Set<IProgressRepo>(TestProgress.Fresh(new ProgressData
        {
            Ship = ShipType.Heavy,
            Unlocked = Owned,
            Levels = new Dictionary<string, int> { ["Weapon.Scatter"] = 5, ["Upgrade.Hull"] = 2 },
        }));
        logic.Bind()
            .OnOutput((in BriefingLogic.Output.VisibilityChanged o) => _visible = o.Visible)
            .OnOutput((in BriefingLogic.Output.PageChanged o) => _choosing = o.Choosing)
            .OnOutput((in BriefingLogic.Output.BuildsChanged o) => _builds = o.Builds)
            .OnOutput((in BriefingLogic.Output.BuildSelectionChanged o) => _choice = o)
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
        logic.Input(new BriefingLogic.Input.BuildConfirmed());

        // ステージ・船、武器4、SP＋スキル2、指揮官＋作業クルー4
        _items.GroupBy(item => item.Section).Select(group => group.Count()).ShouldBe(SectionCounts);

        // 開いたときは船の説明が出ている（500 + 重装型 250 + 船体の強化 40×2）
        _info!.Title.ShouldBe("重装型");
        _info.Stats.ShouldContain(new InfoStat("HP", "830"));
        _info.Stats.ShouldContain(new InfoStat("射撃間隔", "+15%"));

        logic.Input(new BriefingLogic.Input.ItemSelected(2));
        _info!.Title.ShouldBe("拡散弾");
        _info.Stats.ShouldContain(new InfoStat("LV", "5"));
        WeaponDefinition scatter = WeaponCatalog.Get(WeaponType.Scatter);
        float damage = scatter.Spec.Damage * WeaponCatalog.MountMultiplier(scatter, 5);
        _info.Stats.ShouldContain(new InfoStat("威力", $"{damage:0.00} x{scatter.Spec.Pellets}"));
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
        var launches = new List<GameEntry>();
        appRepo.LaunchRequested += launches.Add;

        appRepo.RequestBriefing();
        logic.Input(new BriefingLogic.Input.BuildConfirmed());
        _choosing.ShouldBeFalse();
        // 中身から戻るとビルド選び、もう一度戻るとタイトル
        logic.Input(new BriefingLogic.Input.BackPressed());
        _choosing.ShouldBeTrue();
        _visible.ShouldBeTrue();
        logic.Input(new BriefingLogic.Input.BackPressed());
        _visible.ShouldBeFalse();
        launches.ShouldBeEmpty();

        appRepo.RequestBriefing();
        logic.Input(new BriefingLogic.Input.BuildConfirmed());
        logic.Input(new BriefingLogic.Input.StartPressed());
        launches.ShouldBe(new[] { GameEntry.LastLoadout });
        _visible.ShouldBeFalse();
        logic.Dispose();
    }

    /// <summary>
    /// 最初は前回のビルドを選んでいて、格納庫で保存したビルドに替えて出撃できる
    /// </summary>
    [Test]
    public void SavedBuildsCanBeChosenInsteadOfTheLastOne()
    {
        using var appRepo = new AppRepo();
        BriefingLogic logic = Create(appRepo);
        Loadout saved = new EternalJourney.Game.Domain.GameRepo().ToLoadout() with { SpSkill = SpSkillType.Fortress };
        _saveRepo.SetBuild(2, saved);
        appRepo.RequestBriefing();

        _builds.Count.ShouldBe(1 + BuildSlots.COUNT);
        _choice.Selected.ShouldBe(0);
        _choice.Info.Title.ShouldBe(BuildInfo.LAST_NAME);
        // 空の枠は選べない
        logic.Input(new BriefingLogic.Input.BuildSelected(1));
        _choice.Selected.ShouldBe(0);
        logic.Input(new BriefingLogic.Input.BuildSelected(3));
        _choice.Selected.ShouldBe(3);
        _choice.Info.Title.ShouldBe("ビルド 3");

        logic.Input(new BriefingLogic.Input.BuildConfirmed());
        _items.ShouldContain(item => item.Label == SpSkillCatalog.Get(SpSkillType.Fortress).Name);
        // 見比べて戻っても、選んだ所が残っている
        logic.Input(new BriefingLogic.Input.BackPressed());
        _choice.Selected.ShouldBe(3);
        logic.Input(new BriefingLogic.Input.BuildConfirmed());
        _saveRepo.Loadout!.SpSkill.ShouldNotBe(SpSkillType.Fortress);
        logic.Input(new BriefingLogic.Input.StartPressed());
        _saveRepo.Loadout!.SameAs(saved).ShouldBeTrue();
        logic.Dispose();
    }

    [Test]
    public void WithoutAnyBuildThereIsNothingToLaunch()
    {
        using var appRepo = new AppRepo();
        BriefingLogic logic = Create(appRepo, hasLoadout: false);
        appRepo.RequestBriefing();
        _choice.Selected.ShouldBe(BriefingLogic.NO_SELECTION);
        _choice.CanConfirm.ShouldBeFalse();
        logic.Input(new BriefingLogic.Input.BuildSelected(4));
        logic.Input(new BriefingLogic.Input.BuildConfirmed());
        _choosing.ShouldBeTrue();
        logic.Dispose();
    }

    /// <summary>
    /// 開いていないステージを指すビルドは、最初のステージで出撃する
    /// </summary>
    [Test]
    public void BuildForAClosedStageFallsBackToTheFirstOne()
    {
        using var appRepo = new AppRepo();
        BriefingLogic logic = Create(appRepo);
        _saveRepo.SetLoadout(_saveRepo.Loadout! with { Stage = StageId.Fortress });
        appRepo.RequestBriefing();
        logic.Input(new BriefingLogic.Input.BuildConfirmed());
        logic.Input(new BriefingLogic.Input.StartPressed());
        _saveRepo.Loadout!.Stage.ShouldBe(StageId.Asteroid);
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
