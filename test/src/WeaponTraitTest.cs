namespace EternalJourney.WeaponTrait;

using Chickensoft.GoDotTest;
using EternalJourney.Cores.Models.Weapon;
using Godot;
using Shouldly;

public class WeaponTraitTest : TestClass
{
    public WeaponTraitTest(Node testScene) : base(testScene) { }

    [Test]
    public void HiddenGaugeStillLimitsFiring()
    {
        WeaponTrait trait = GD.Load<PackedScene>("res://src/weapon_trait/WeaponTrait.tscn").Instantiate<WeaponTrait>();
        TestScene.AddChild(trait);
        using var config = new WeaponTraitConfig { Type = WeaponTraitType.Reload, Capacity = 2f, CostPerShot = 1f, LockTime = 1f };

        // 船の武器はゲージを出す
        trait.Configure(config);
        trait.Visible.ShouldBeTrue();

        // 敵の武器はゲージを隠すが、撃ち切れば止まる
        trait.GaugeVisible = false;
        trait.Configure(config);
        trait.Visible.ShouldBeFalse();
        trait.NotifyFired();
        trait.CanFire.ShouldBeTrue();
        trait.NotifyFired();
        trait.CanFire.ShouldBeFalse();
        trait.Visible.ShouldBeFalse();

        // プールから再出現しても隠れたまま
        TestScene.RemoveChild(trait);
        TestScene.AddChild(trait);
        trait.Visible.ShouldBeFalse();
        trait.QueueFree();
    }
}
