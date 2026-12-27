namespace EternalJourney.Cores.Models;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

public class CatalogIconPathTest : TestClass
{
    public CatalogIconPathTest(Node testScene) : base(testScene) { }

    [Test]
    public void AllIconPathsPointToExistingResources()
    {
        var paths = Enum.GetValues<SkillType>().Where(t => t != SkillType.None).Select(SkillInfo.GetIcon)
            .Concat(SpSkillCatalog.All.Select(d => d.IconPath))
            .Concat(Enum.GetValues<ResearchTarget>().Select(ResearchCardCatalog.TargetIcon))
            .Concat(WeaponCatalog.All.Select(d => d.IconPath))
            .Concat(CrewCatalog.Commanders.Concat(CrewCatalog.Workers).SelectMany(d => new[] { d.SpritePath, d.IconPath }))
            .ToArray();

        foreach (string path in paths)
        {
            path.ShouldNotBeNullOrEmpty();
            ResourceLoader.Exists(path).ShouldBeTrue(path);
        }
    }
}
