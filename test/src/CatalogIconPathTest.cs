namespace EternalJourney.Cores.Models;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

public class CatalogIconPathTest : TestClass
{
    public CatalogIconPathTest(Node testScene) : base(testScene) { }

    [Test]
    public void AllIconPathsPointToExistingResources()
    {
        var paths = SkillCatalog.All.Select(d => d.IconPath)
            .Concat(SpSkillCatalog.All.Select(d => d.IconPath))
            .Concat(Enum.GetValues<ResearchTarget>().Select(ResearchCardCatalog.TargetIcon))
            .Concat(WeaponCatalog.All.SelectMany(d => new[] { d.IconPath, d.ScenePath }))
            .Concat(CrewCatalog.Commanders.Concat(CrewCatalog.Workers).SelectMany(d => new[] { d.SpritePath, d.IconPath }))
            .Concat(ProgressCatalog.All.Select(d => d.IconPath))
            .Concat(CodexCatalog.All.Select(d => d.IconPath))
            .Concat(ShipCatalog.All.SelectMany(d => new[] { d.SpritePath, d.GlowPath, d.IconPath, d.ModelPath }))
            .Concat(StageCatalog.All.Select(d => d.ImagePath))
            .Concat(Enum.GetValues<StatusElement>().Select(StatusElements.IconPathOf))
            .ToArray();

        foreach (string path in paths)
        {
            path.ShouldNotBeNullOrEmpty();
            ResourceLoader.Exists(path).ShouldBeTrue(path);
        }
    }
}
