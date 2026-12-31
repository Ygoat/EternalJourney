namespace EternalJourney.ResearchUI.State;

using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

public class ResearchUILogicCardViewTest : TestClass
{
    public ResearchUILogicCardViewTest(Node testScene) : base(testScene) { }

    [Test]
    public void ToViewsBuildsCardContents()
    {
        var views = ResearchUILogic.ToViews(new[]
        {
            new ResearchCard(ResearchCardType.AtkUp, ResearchRarity.Rare),
            new ResearchCard(ResearchCardType.ShipDefUp, ResearchRarity.Legendary),
        }, new ResearchContext(new[] { WeaponType.Explosion }, System.Array.Empty<SkillType>(), default, default));

        views.Count.ShouldBe(2);
        views[0].ShouldBe(new ResearchUILogic.CardView(
            ResearchRarity.Rare, ResearchTarget.Weapon, "WEAPON", "攻撃力増強", "+20%", "全ダメージ", "RARE", "進化 分裂爆発 Ⅰ 1/2", Works: true, ResearchCardCatalog.IconOf(ResearchCardType.AtkUp)));
        views[1].TargetText.ShouldBe("SHIP");
        views[1].Rarity.ShouldBe(ResearchRarity.Legendary);
        views[1].Hint.ShouldBe("");
    }

    /// <summary>
    /// 今の装備で効かないカードは、その旨を書いて暗くする
    /// </summary>
    [Test]
    public void UselessCardsSaySo()
    {
        var views = ResearchUILogic.ToViews(new[]
        {
            new ResearchCard(ResearchCardType.ReachUp, ResearchRarity.Rare),
            new ResearchCard(ResearchCardType.HealUp, ResearchRarity.Rare),
            new ResearchCard(ResearchCardType.AtkUp, ResearchRarity.Common),
        }, new ResearchContext(new[] { WeaponType.Normal }, new[] { SkillType.PowerShot }, SpSkillType.Annihilate, default));

        views[0].Works.ShouldBeFalse();
        views[0].Hint.ShouldBe("今の装備では効かない");
        views[1].Works.ShouldBeFalse();
        views[2].Works.ShouldBeTrue();
        views[2].Hint.ShouldNotBe("今の装備では効かない");
    }

    [Test]
    public void ValueIsSplitFromTheDescription()
    {
        ResearchCardDefinition hp = ResearchCardCatalog.Get(ResearchCardType.ShipMaxHpUp);
        hp.DescribeValue(ResearchRarity.Common).ShouldBe("+50");
        hp.DescribeSubject().ShouldBe("最大HP（同量回復）");
        ResearchCardCatalog.Get(ResearchCardType.BuffDurationUp).DescribeValue(ResearchRarity.Rare).ShouldBe("+2秒");

        // 数値のあるカードはすべて取り出せて、説明文に書式が残らない
        foreach (ResearchCardDefinition def in ResearchCardCatalog.All)
        {
            def.DescribeValue(ResearchRarity.Epic).ShouldNotBeEmpty();
            def.DescribeSubject().ShouldNotContain("{");
        }
        // 進化カードは説明文だけ
        ResearchCardDefinition evolution = ResearchCardCatalog.Get(ResearchCardType.SplitBlast);
        evolution.DescribeValue(ResearchRarity.Evolution).ShouldBe("");
        evolution.DescribeSubject().ShouldBe(evolution.Describe(ResearchRarity.Evolution));
    }
}
