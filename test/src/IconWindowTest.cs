namespace EternalJourney.BattleUI;

using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.BattleUI.State;
using EternalJourney.Cores.Models.Research;
using Godot;
using Shouldly;

public class IconWindowTest : TestClass
{
    private static readonly IconWindow Window = new(IconSize: 56f, Gap: 6f, Height: 626f, ButtonHeight: 48f);

    public IconWindowTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 収まる間はすべて見せ、収まらなくなったら▲▼の場所を空けて、切れ目なく見せる
    /// </summary>
    [Test]
    public void ButtonsTakeSpaceOnlyWhenTheIconsDoNotFit()
    {
        Window.Overflows(10).ShouldBeFalse();
        Window.VisibleRows(10).ShouldBe(10);
        Window.LastTop(10).ShouldBe(0);
        Window.VisibleHeight(0).ShouldBe(0f);

        Window.Overflows(11).ShouldBeTrue();
        Window.VisibleRows(11).ShouldBe(8);
        Window.LastTop(11).ShouldBe(3);
        (Window.VisibleHeight(11) + (2f * (48f + 6f))).ShouldBeLessThanOrEqualTo(626f);
    }

    /// <summary>
    /// 見えているアイコンでは動かさず、隠れているアイコンは見える所まで送る
    /// </summary>
    [Test]
    public void ScrollsOnlyAsFarAsNeeded()
    {
        Window.TopToShow(5, 2, 20).ShouldBe(2);
        Window.TopToShow(19, 2, 20).ShouldBe(12);
        Window.TopToShow(1, 6, 20).ShouldBe(1);
        Window.TopToShow(0, 0, 0).ShouldBe(0);
    }

    /// <summary>
    /// 実際の画面でも、あふれたときだけ▲▼が出て、増えたアイコンの側へ送られている
    /// </summary>
    [Test]
    public void ShowsTheButtonsInTheScene()
    {
        AcquiredIcons icons = GD.Load<PackedScene>("res://src/battle_ui/AcquiredIcons.tscn").Instantiate<AcquiredIcons>();
        TestScene.AddChild(icons);
        icons.ShowCards(Cards(10));
        icons.UpButton.Visible.ShouldBeFalse();

        icons.ShowCards(Cards(14));
        icons.UpButton.Visible.ShouldBeTrue();
        icons.UpButton.Disabled.ShouldBeFalse();
        icons.DownButton.Disabled.ShouldBeTrue();
        icons.List.GetChildCount().ShouldBe(14);

        icons.GetNode<Button>("%UpButton").EmitSignal(BaseButton.SignalName.Pressed);
        icons.UpButton.Disabled.ShouldBeTrue();
        icons.DownButton.Disabled.ShouldBeFalse();
        icons.QueueFree();
    }

    /// <summary>
    /// HP は小数第1位まで出し、残っている限り 0.0 にはしない
    /// </summary>
    [Test]
    public void HpShowsOneDecimal()
    {
        BattleUILogic.HpText(480f, 500f, 0f).ShouldBe("HP 480.0 / 500.0");
        BattleUILogic.HpText(123.4f, 500f, 12.34f).ShouldBe("HP 123.4 / 500.0 +12.4");
        BattleUILogic.HpText(0.02f, 500f, 0f).ShouldBe("HP 0.1 / 500.0");
        BattleUILogic.HpText(0f, 500f, 0f).ShouldBe("HP 0.0 / 500.0");
    }

    private static BattleUILogic.AcquiredCardIcon[] Cards(int count) => Enumerable.Range(0, count)
        .Select(i => new BattleUILogic.AcquiredCardIcon(ResearchCardCatalog.All[i].IconPath, "", ResearchRarity.Common)).ToArray();
}
