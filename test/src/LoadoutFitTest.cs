namespace EternalJourney.Cores.Models.Skill;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.UiFx;
using Godot;
using Shouldly;

public class LoadoutFitTest : TestClass
{
    public LoadoutFitTest(Node testScene) : base(testScene) { }

    private static readonly WeaponType[] Bullets = { WeaponType.Normal, WeaponType.Gatling, WeaponType.Scatter, WeaponType.Penetrate };

    private static readonly WeaponType[] Beams = { WeaponType.Laser, WeaponType.PiercingLaser, WeaponType.Flame, WeaponType.Flame };

    private static Fit Of(SkillType skill, WeaponType[] weapons) => LoadoutFit.Of(SkillCatalog.Get(skill), weapons);

    private static Fit Of(SpSkillType sp, WeaponType[] weapons) => LoadoutFit.Of(SpSkillCatalog.Get(sp), weapons);

    [Test]
    public void BulletSkillsFitBulletsButNotBeams()
    {
        Of(SkillType.BulletSpdUp, Bullets).ShouldBe(Fit.Good);
        Of(SkillType.BulletSpdUp, Beams).ShouldBe(Fit.Weak);
        Of(SpSkillType.BulletStorm, Bullets).ShouldBe(Fit.Good);
        Of(SpSkillType.BulletStorm, Beams).ShouldBe(Fit.Weak);
        // 武器を選ばない効果には、印を付けない
        Of(SkillType.Heal, Bullets).ShouldBe(Fit.Neutral);
        Of(SkillType.Heal, Beams).ShouldBe(Fit.Neutral);
        Of(SpSkillType.Barrier, Beams).ShouldBe(Fit.Neutral);
    }

    [Test]
    public void SpThatStartsAReactionFits()
    {
        // 燃焼させるSPは、腐食の武器の爆燃につながる
        Of(SpSkillType.SolarFlare, new[] { WeaponType.Toxic }).ShouldBe(Fit.Good);
        // 同じ属性や、属性のない武器とは何も起きない
        Of(SpSkillType.SolarFlare, new[] { WeaponType.Flame }).ShouldBe(Fit.Neutral);
        Of(SpSkillType.SolarFlare, new[] { WeaponType.Laser }).ShouldBe(Fit.Neutral);
        // 停止は掛け合わせを起こさない
        Of(SpSkillType.AbsoluteZero, new[] { WeaponType.Explosion }).ShouldBe(Fit.Neutral);
    }

    /// <summary>
    /// どの武器でも、効くスキルとSPが十分に残る（暗いタイルばかりにならない）
    /// </summary>
    [Test]
    public void MostChoicesStayOpenForEveryWeapon()
    {
        foreach (WeaponDefinition weapon in WeaponCatalog.All)
        {
            WeaponType[] weapons = Enumerable.Repeat(weapon.Type, WeaponCatalog.SLOT_COUNT).ToArray();
            SkillCatalog.All.Count(skill => LoadoutFit.Of(skill, weapons) != Fit.Weak).ShouldBeGreaterThanOrEqualTo(15, weapon.Name);
            SpSkillCatalog.All.Count(sp => LoadoutFit.Of(sp, weapons) != Fit.Weak).ShouldBeGreaterThanOrEqualTo(20, weapon.Name);
        }
    }

    /// <summary>
    /// すべてのスキルとSPスキルのアイコンに色が付き、色ごとに名前がある
    /// </summary>
    [Test]
    public void EverySkillHasAColouredTone()
    {
        SkillCatalog.All.Select(skill => skill.Tone).Concat(SpSkillCatalog.All.Select(sp => sp.Tone)).ShouldAllBe(tone => tone != EffectTone.None);
        EffectTone[] tones = Enum.GetValues<EffectTone>().Where(tone => tone != EffectTone.None).ToArray();
        tones.Select(EffectColors.Of).Distinct().Count().ShouldBe(tones.Length);
        tones.Select(EffectTones.NameOf).Distinct().Count().ShouldBe(tones.Length);
    }

    [Test]
    public void MarksFollowTheFit()
    {
        TileMark.Of(Fit.Good).ShouldBe(new TileMark(MarkTone.Good, "合う"));
        TileMark.Of(Fit.Weak).Stands.ShouldBeFalse();
        TileMark.Of(Fit.Neutral).ShouldBe(default);
    }
}
