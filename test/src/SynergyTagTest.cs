namespace EternalJourney.InfoPanel;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Repositories;
using Godot;
using Shouldly;

/// <summary>
/// 掛け合わせの札（名前だけを並べ、マウスを乗せると説明が出る）
/// </summary>
public class SynergyTagTest : TestClass
{
    public SynergyTagTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 説明の数値が、実際に使う設定と合っている
    /// </summary>
    [Test]
    public void DetailsMatchTheConfig()
    {
        StatusConfig all = StatusConfigReader.Load();
        StatusReactionConfig config = all.Reactions;
        var expected = new Dictionary<StatusReaction, string[]>
        {
            [StatusReaction.ThermalShock] = new[] { $"{config.ThermalShock.Power:0.##}倍" },
            [StatusReaction.Deflagration] = new[] { $"{config.Deflagration.EnhancedPower:0.##}倍" },
            [StatusReaction.Shatter] = new[] { $"{config.Shatter.Expire:0.##}秒以内", $"{config.Shatter.Multiplier:0.##}倍" },
            [StatusReaction.Halt] = new[] { $"{config.Halt.Duration:0.##}秒間" },
            [StatusReaction.Misfire] = new[] { $"{config.Misfire.Multiplier:0.##}倍", $"{config.Misfire.EnhancedMultiplier:0.##}倍" },
            [StatusReaction.Spreadfire] = new[] { $"{config.Spreadfire.EnhancedMultiplier:0.##}倍" },
            [StatusReaction.Permeation] = new[] { $"{config.Permeation.EnhancedMultiplier:0.##}倍" },
            [StatusReaction.Electrolysis] = new[]
            {
                $"{config.Electrolysis.IntervalDivisor:0.##}分の1", $"{config.Electrolysis.EnhancedIntervalDivisor:0.##}分の1",
            },
            [StatusReaction.Collapse] = new[]
            {
                $"{config.Collapse.Interval:0.##}秒ごと", $"{config.Collapse.Rate * 100f:0.##}%ずつ", $"{config.Collapse.EnhancedRate * 100f:0.##}%ずつ",
                $"最大{all.Profiles.Normal.CollapseMax * 100f:0.##}%", $"ボスは{all.Profiles.Boss.CollapseMax * 100f:0.##}%",
            },
            [StatusReaction.Leakage] = new[]
            {
                $"{config.Leakage.MaxTargets}体", $"{config.Leakage.EnhancedPower / config.Leakage.Power:0.##}倍",
            },
        };
        foreach (StatusReactionDefinition def in StatusReactions.All)
        {
            foreach (string part in expected[def.Reaction])
            {
                def.Detail.ShouldContain(part, customMessage: def.Name);
            }
        }
    }

    [Test]
    public void ListFollowsTheMountedWeapons()
    {
        SynergyTag.ListOf(Array.Empty<WeaponType>()).ShouldBeEmpty();
        SynergyTag.ListOf(new[] { WeaponType.Flame, WeaponType.Flame, WeaponType.Laser }).ShouldBeEmpty();
        SynergyTag.ListOf(new[] { WeaponType.Flame, WeaponType.Cold, WeaponType.Toxic, WeaponType.Virus }).Select(tag => tag.Name)
            .ShouldBe(new[] { "熱衝撃", "爆燃", "浸透", "伝染" });
    }

    /// <summary>
    /// 札は名前だけで、組がいちばん多いときも欄に収まる。乗せると説明が上に出て、離すと消える
    /// </summary>
    [Test]
    public async Task HoverShowsTheDetailAboveTheTag()
    {
        const float WIDTH = 608f;
        var holder = new Control { Theme = GD.Load<Theme>("res://assets/theme/GameTheme.tres") };
        TestScene.AddChild(holder);
        var row = new SynergyTags
        {
            FontSize = 22,
            PopupScene = GD.Load<PackedScene>("res://src/info_panel/InfoPopup.tscn"),
            Position = new Vector2(20f, 500f),
        };
        row.AddThemeConstantOverride("separation", 12);
        holder.AddChild(row);
        // 違う属性を4つ並べると、掛け合わせは6つになる
        IReadOnlyList<SynergyTag> tags = SynergyTag.ListOf(
            new[] { WeaponType.Flame, WeaponType.Cold, WeaponType.Toxic, WeaponType.Thunder });
        tags.Count.ShouldBe(6);
        row.Show(tags);
        await Frames();

        Label[] labels = row.GetChildren().OfType<Label>().ToArray();
        labels.Select(label => label.Text).ShouldBe(tags.Select(tag => tag.Name));
        row.Size.X.ShouldBeLessThanOrEqualTo(WIDTH);
        InfoPopup popup = row.GetChildren().OfType<InfoPopup>().Single();
        popup.Visible.ShouldBeFalse();

        labels[1].EmitSignal(Control.SignalName.MouseEntered);
        await Frames();
        popup.Visible.ShouldBeTrue();
        popup.GetNode("%Entry").GetNode<Label>("%Title").Text.ShouldBe(tags[1].Name);
        popup.GetGlobalRect().End.Y.ShouldBeLessThan(labels[1].GlobalPosition.Y);
        popup.GlobalPosition.X.ShouldBeGreaterThanOrEqualTo(popup.Edge);

        labels[1].EmitSignal(Control.SignalName.MouseExited);
        popup.Visible.ShouldBeFalse();
        holder.Free();
    }

    private async Task Frames()
    {
        for (int i = 0; i < 3; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
