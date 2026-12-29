namespace EternalJourney.Cores.Models.Audio;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.ResearchUI.State;
using Godot;
using Shouldly;

public class SoundCatalogTest : TestClass
{
    public SoundCatalogTest(Node testScene) : base(testScene) { }

    [Test]
    public void EveryWeaponHasSounds()
    {
        foreach (WeaponType type in Enum.GetValues<WeaponType>())
        {
            SoundCue[] cues = WeaponSoundCatalog.IsBeam(type)
                ? new[] { WeaponSoundCatalog.BeamStart(type), WeaponSoundCatalog.BeamLoop(type) }
                : new[] { WeaponSoundCatalog.Shot(type) };
            foreach (SoundCue cue in cues)
            {
                ResourceLoader.Exists(cue.Path).ShouldBeTrue(cue.Path);
            }
        }
    }

    [Test]
    public void BeamSoundsLoop()
    {
        foreach (WeaponType type in Enum.GetValues<WeaponType>().Where(WeaponSoundCatalog.IsBeam))
        {
            var stream = GD.Load<AudioStreamWav>(WeaponSoundCatalog.BeamLoop(type).Path);
            stream.LoopMode.ShouldBe(AudioStreamWav.LoopModeEnum.Forward, type.ToString());
            stream.LoopEnd.ShouldBeGreaterThan(stream.MixRate, type.ToString());
        }
    }

    [Test]
    public void VolumeBusesExist()
    {
        foreach (string name in new[] { AudioBus.MASTER, AudioBus.BGM, AudioBus.SE })
        {
            AudioServer.GetBusIndex(name).ShouldBeGreaterThanOrEqualTo(0, name);
        }
        // ファンファーレも SE の音量に従う
        AudioServer.GetBusSend(AudioServer.GetBusIndex("Fanfare")).ToString().ShouldBe(AudioBus.SE);
    }

    [Test]
    public void EveryBattleTrackHasItsOwnFanfare()
    {
        BgmTrack[] tracks = { BgmTrack.Battle, BgmTrack.Boss, BgmTrack.Nebula, BgmTrack.Graveyard, BgmTrack.Fortress };
        FanfareSet[] sets = tracks.Select(FanfareCatalog.For).ToArray();
        sets.Select(s => s.StartPath).Distinct().Count().ShouldBe(tracks.Length);
        foreach (string path in sets.SelectMany(s => new[] { s.StartPath, s.RevealPath, s.GrandPath }))
        {
            ResourceLoader.Exists(path).ShouldBeTrue(path);
        }
        // カードは最大5枚。めくるたびに高くなる
        foreach (FanfareSet set in sets)
        {
            set.ChimePitches.Count.ShouldBeGreaterThanOrEqualTo(5);
            set.ChimePitches.ShouldBe(set.ChimePitches.OrderBy(p => p));
        }
        FanfareCatalog.For(BgmTrack.None).ShouldBe(FanfareCatalog.For(BgmTrack.Battle));
    }

    [Test]
    public void GrandFanfareIsForLegendaryOrBetter()
    {
        FanfareSet set = FanfareCatalog.For(BgmTrack.Boss);
        ResearchUILogic.SoundsFor(set, ResearchRarity.Epic).FanfarePath.ShouldBe(set.RevealPath);
        ResearchUILogic.SoundsFor(set, ResearchRarity.Legendary).FanfarePath.ShouldBe(set.GrandPath);
    }
}
