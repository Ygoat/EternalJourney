namespace EternalJourney.SelectUI.State;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.App.Domain;
using EternalJourney.Game.Domain;
using Godot;
using Shouldly;

public class SelectWeaponUILogicTest : TestClass
{
    public SelectWeaponUILogicTest(Node testScene) : base(testScene) { }

    private static SelectWeaponUILogic Create(GameRepo repo, out Func<SelectWeaponUILogic.Output.SelectionChanged> last, IProgressRepo? progress = null)
    {
        var logic = new SelectWeaponUILogic();
        logic.Set<IGameRepo>(repo);
        logic.Set<IProgressRepo>(progress ?? TestProgress.Everything());
        logic.Set(new Random(11));
        SelectWeaponUILogic.Output.SelectionChanged latest = default;
        var binding = logic.Bind();
        binding.OnOutput((in SelectWeaponUILogic.Output.SelectionChanged o) => latest = o);
        logic.Start<SelectWeaponUIState.Idle>();
        last = () => latest;
        return logic;
    }

    private static int Index(WeaponType type) => WeaponCatalog.IndexOf(type);

    [Test]
    public void WeaponsFillSlotsTopLeftTopRightBottomLeftBottomRight()
    {
        using var repo = new GameRepo();
        int notified = 0;
        repo.WeaponSelected += () => notified++;
        var logic = Create(repo, out var last);
        last().CanConfirm.ShouldBeFalse();

        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Normal)));
        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Laser)));
        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Flame)));
        last().CanConfirm.ShouldBeFalse();
        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Cold)));

        // 銃座は 0: 左上 / 1: 左下 / 2: 右上 / 3: 右下
        last().Slots[0].Label.ShouldContain("通常弾");
        last().Slots[2].Label.ShouldContain("レーザー");
        last().Slots[1].Label.ShouldContain("火炎");
        last().Slots[3].Label.ShouldContain("冷気");
        last().Equipped[Index(WeaponType.Explosion)].ShouldBeFalse();
        last().Equipped[Index(WeaponType.Laser)].ShouldBeTrue();
        last().CanConfirm.ShouldBeTrue();

        logic.Input(new SelectWeaponUILogic.Input.ConfirmPressed());
        notified.ShouldBe(1);
        repo.SelectedWeapons.ShouldBe(new[] { WeaponType.Normal, WeaponType.Flame, WeaponType.Laser, WeaponType.Cold });
        logic.Dispose();
    }

    [Test]
    public void SelectedSlotReceivesNextWeapon()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out var last);
        for (int i = 0; i < WeaponCatalog.SLOT_COUNT; i++)
        {
            logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Normal)));
        }

        // 満杯で銃座を選んでいなければ何も変わらない
        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Cold)));
        last().Equipped[Index(WeaponType.Cold)].ShouldBeFalse();

        // 右下を選んでから冷気を選ぶと右下だけ入れ替わる
        logic.Input(new SelectWeaponUILogic.Input.SlotPressed(3));
        last().ActiveSlot.ShouldBe(3);
        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Cold)));
        last().ActiveSlot.ShouldBe(SelectWeaponUILogic.NO_SLOT);
        last().Slots[3].Label.ShouldContain("冷気");
        last().Slots[0].Label.ShouldContain("通常弾");
        logic.Dispose();
    }

    [Test]
    public void PressingActiveSlotAgainEmptiesIt()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out var last);
        logic.Input(new SelectWeaponUILogic.Input.RandomPressed());
        last().CanConfirm.ShouldBeTrue();

        logic.Input(new SelectWeaponUILogic.Input.SlotPressed(2));
        logic.Input(new SelectWeaponUILogic.Input.SlotPressed(2));

        last().Slots[2].Label.ShouldContain(SelectWeaponUILogic.EMPTY_LABEL);
        last().CanConfirm.ShouldBeFalse();
        // 空いた右上に次の武器が入る
        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Explosion)));
        last().Slots[2].Label.ShouldContain("爆発弾");
        logic.Dispose();
    }

    [Test]
    public void LockedWeaponsCannotBeEquippedOrRolled()
    {
        using var repo = new GameRepo();
        using ProgressRepo progress = TestProgress.Fresh();
        var logic = Create(repo, out var last, progress);

        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Explosion)));
        last().Equipped.ShouldAllBe(equipped => !equipped);
        last().Info.Single().Caption.ShouldContain("LOCKED");

        for (int i = 0; i < 50; i++)
        {
            logic.Input(new SelectWeaponUILogic.Input.RandomPressed());
            last().CanConfirm.ShouldBeTrue();
            last().Equipped[Index(WeaponType.Explosion)].ShouldBeFalse();
            last().Equipped[Index(WeaponType.Scatter)].ShouldBeFalse();
        }
        logic.Dispose();
    }

    [Test]
    public void RandomFillsEverySlotWithValidWeapon()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out var last);

        logic.Input(new SelectWeaponUILogic.Input.RandomPressed());

        last().Slots.Count.ShouldBe(WeaponCatalog.SLOT_COUNT);
        last().Slots.ShouldAllBe(s => !s.Label.Contains(SelectWeaponUILogic.EMPTY_LABEL));
        last().Info.Count.ShouldBe(WeaponCatalog.SLOT_COUNT);
        logic.Dispose();
    }

    /// <summary>
    /// 1つ積むと、相手になる武器に★が付き、組が成立したら名前だけの札が出る
    /// </summary>
    [Test]
    public void PartnersAreMarkedAndFormedReactionsAreListed()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out _);
        SelectWeaponUILogic.Output.SynergyChanged shown = default;
        TabView? tabs = null;
        logic.Bind()
            .OnOutput((in SelectWeaponUILogic.Output.SynergyChanged o) => shown = o)
            .OnOutput((in SelectWeaponUILogic.Output.TabChanged o) => tabs = o.View);

        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Cold)));
        shown.Marks[Index(WeaponType.Flame)].ShouldBe(new TileMark(MarkTone.Detonation, TileMark.STAR, MarkPlace.Corner));
        shown.Marks[Index(WeaponType.Virus)].ShouldBe(new TileMark(MarkTone.Infection, TileMark.STAR, MarkPlace.Corner));
        shown.Marks[Index(WeaponType.Gatling)].Stands.ShouldBeFalse();
        shown.Marks[Index(WeaponType.Cold)].Stands.ShouldBeFalse();
        tabs!.Marks.ShouldContain(MarkTone.Detonation);
        // 1つも起こせないうちは、起こし方を案内する
        shown.Synergies.ShouldBeEmpty();
        shown.Hint.ShouldBe(SynergyTag.HINT);

        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Flame)));
        SynergyTag formed = shown.Synergies.ShouldHaveSingleItem();
        formed.Tone.ShouldBe(MarkTone.Detonation);
        formed.Name.ShouldBe("熱衝撃");
        shown.Hint.ShouldBeEmpty();
        formed.Detail.Body.ShouldContain("30倍");
        formed.Detail.Stats.ShouldHaveSingleItem().Value.ShouldBe("燃焼 Lv3 ＋ 凍結 Lv3");

        // 装備した武器どうしで起きるときも★を付ける
        shown.Marks[Index(WeaponType.Flame)].ShouldBe(new TileMark(MarkTone.Detonation, TileMark.STAR, MarkPlace.Corner));
        shown.Marks[Index(WeaponType.Cold)].Stands.ShouldBeTrue();
        logic.Dispose();
    }

    /// <summary>
    /// 装備している銃座を、セットする順（左上 → 右上 → 左下 → 右下）に並べて出す
    /// </summary>
    [Test]
    public void EquippedWeaponsShowTheirSlots()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out var last);
        int normal = Index(WeaponType.Normal);
        last().SlotNames.ShouldAllBe(names => names.Count == 0);

        string[] expected = { "左上", "右上", "左下", "右下" };
        for (int count = 1; count <= expected.Length; count++)
        {
            logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(normal));
            last().SlotNames[normal].ShouldBe(expected.Take(count));
        }

        // 左上だけを付け替える
        logic.Input(new SelectWeaponUILogic.Input.SlotPressed(0));
        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Cold)));
        last().SlotNames[Index(WeaponType.Cold)].ShouldBe(expected.Take(1));
        last().SlotNames[normal].ShouldBe(expected.Skip(1));
        logic.Dispose();
    }

    /// <summary>
    /// 状態異常を持つ武器だけに、タイルと銃座の両方でそのアイコンが付く
    /// </summary>
    [Test]
    public void StatusIconsFollowTheWeapon()
    {
        using var repo = new GameRepo();
        var logic = Create(repo, out var last);
        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Flame)));
        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Laser)));
        last().Slots[0].StatusPath.ShouldBe(StatusElements.IconPathOf(StatusElement.Burn));
        last().Slots[2].StatusPath.ShouldBeEmpty();
        last().Slots[1].StatusPath.ShouldBeEmpty();
        foreach (WeaponDefinition weapon in WeaponCatalog.All)
        {
            string path = SelectWeaponUILogic.StatusPathOf(weapon);
            (path.Length > 0).ShouldBe(weapon.Element is not null, weapon.Name);
            (path.Length == 0 || ResourceLoader.Exists(path)).ShouldBeTrue(weapon.Name);
        }
        logic.Dispose();
    }

    /// <summary>
    /// 解放していない武器には、相性がよくても印を付けない
    /// </summary>
    [Test]
    public void LockedPartnersAreNotMarked()
    {
        using var repo = new GameRepo();
        using ProgressRepo progress = TestProgress.Fresh();
        var logic = Create(repo, out _, progress);
        SelectWeaponUILogic.Output.SynergyChanged shown = default;
        logic.Bind().OnOutput((in SelectWeaponUILogic.Output.SynergyChanged o) => shown = o);

        logic.Input(new SelectWeaponUILogic.Input.WeaponPressed(Index(WeaponType.Normal)));
        for (int i = 0; i < WeaponCatalog.All.Count; i++)
        {
            if (shown.Marks[i].Stands)
            {
                progress.CanUse(Cores.Models.Progress.ProgressCatalog.IdOf(WeaponCatalog.All[i].Type)).ShouldBeTrue();
            }
        }
        shown.Marks[Index(WeaponType.Flame)].Stands.ShouldBeTrue();
        logic.Dispose();
    }
}
