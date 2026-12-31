namespace EternalJourney.Bullet;

using System.Linq;
using System.Threading.Tasks;
using Chickensoft.AutoInject;
using Chickensoft.GoDotTest;
using Chickensoft.Introspection;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Bullet.Blast;
using EternalJourney.Bullet.Standard;
using EternalJourney.Bullet.Standard.State;
using EternalJourney.Bullet.Strategies.Collision;
using EternalJourney.BulletFactory.Standard;
using EternalJourney.Cores.Pooling;
using EternalJourney.Weapon.Standard;
using Godot;
using Shouldly;

/// <summary>
/// 弾に必要な依存を配る、テスト用の戦場
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BulletField : Node2D, IProvide<IBattleRepo>, IProvide<IAppRepo>
{
    public override void _Notification(int what) => this.Notify(what);

    public BattleRepo Battle { get; } = new();

    public AppRepo App { get; } = new();

    IBattleRepo IProvide<IBattleRepo>.Value() => Battle;

    IAppRepo IProvide<IAppRepo>.Value() => App;

    public void OnReady() => this.Provide();
}

/// <summary>
/// 弾のノードの少なさと、プールの確認
/// </summary>
public class BulletPoolSceneTest : TestClass
{
    public BulletPoolSceneTest(Node testScene) : base(testScene) { }

    /// <summary>
    /// 爆発しない弾は、爆風のノードを持たず、5ノードで済む。爆発する弾は、必ず爆風を出せる種類になっている
    /// </summary>
    [Test]
    public void OnlyExplodingBulletsCarryBlastNodes()
    {
        string[] scenes = DirAccess.GetFilesAt("res://src/bullet").Where(file => file.EndsWith(".tscn")).ToArray();
        scenes.Length.ShouldBeGreaterThan(10);
        foreach (string scene in scenes)
        {
            StandardBullet bullet = GD.Load<PackedScene>($"res://src/bullet/{scene}").Instantiate<StandardBullet>();
            (bullet is BlastBullet).ShouldBe(bullet.CollisionStrategyResource is ExplosionCollisionStrategyResource, scene);
            if (bullet is not BlastBullet)
            {
                (1 + bullet.FindChildren("*", "", true, false).Count).ShouldBeLessThanOrEqualTo(5, scene);
            }
            bullet.Free();
        }
    }

    /// <summary>
    /// 作り置きしすぎた弾を片付けても、撃つたびに必ず弾が出る
    /// </summary>
    [Test]
    public async Task EveryShotComesOutEvenAfterTrimming()
    {
        const int burst = 30;
        var field = new BulletField();
        TestScene.AddChild(field);
        StandardBulletFactory gun = GD.Load<PackedScene>("res://src/bullet_factory/standard/StandardBulletFactory.tscn").Instantiate<StandardBulletFactory>();
        gun.BulletScene = GD.Load<PackedScene>("res://src/bullet/01_NormalBullet.tscn");
        gun.WaitTime = 0.001f;
        field.AddChild(gun);
        int fired = 0;
        gun.Fired += () => fired++;

        await Shoot(gun, burst);
        fired.ShouldBe(burst);
        gun.ActiveCount.ShouldBe(burst);
        await Clear(field);
        gun.ActiveCount.ShouldBe(0);
        gun.CreatedCount.ShouldBe(burst);

        const int calm = PoolTrimmer.WINDOW * 2 + burst;
        for (int i = 0; i < calm; i++)
        {
            await Shoot(gun, 1);
            await Clear(field);
        }
        fired.ShouldBe(burst + calm);
        gun.CreatedCount.ShouldBeLessThan(5);
        field.QueueFree();
    }

    /// <summary>
    /// 群れで撃つ軍隊型の砲は威力を下げてあり、その割合が弾まで届く
    /// </summary>
    [Test]
    public async Task SwarmGunsHitTheShipSoftly()
    {
        Node enemy = GD.Load<PackedScene>("res://src/enemy/07_SwarmEnemy.tscn").Instantiate();
        StandardWeapon[] guns = enemy.GetChildren().OfType<StandardWeapon>().ToArray();
        guns.Length.ShouldBe(2);
        guns.ShouldAllBe(weapon => weapon.ShipDamageRate > 0f && weapon.ShipDamageRate < 1f);
        float rate = guns[0].ShipDamageRate;
        enemy.Free();

        var field = new BulletField();
        TestScene.AddChild(field);
        StandardBulletFactory gun = GD.Load<PackedScene>("res://src/bullet_factory/standard/StandardBulletFactory.tscn").Instantiate<StandardBulletFactory>();
        gun.BulletScene = GD.Load<PackedScene>("res://src/bullet/01_NormalBullet.tscn");
        gun.WaitTime = 0.001f;
        gun.ShipDamageRate = rate;
        field.AddChild(gun);
        await Shoot(gun, 1);
        field.GetChildren().OfType<StandardBullet>().Single().ShipDamageRate.ShouldBe(rate);
        field.QueueFree();
    }

    private async Task Shoot(StandardBulletFactory gun, int count)
    {
        for (int i = 0; i < count; i++)
        {
            int before = gun.ActiveCount;
            // 前の射撃の待ち時間が終わるまで、引き金を引き続ける
            for (int frame = 0; frame < 30 && gun.ActiveCount == before; frame++)
            {
                gun.GenerateBullet();
                await Frame();
            }
            gun.ActiveCount.ShouldBe(before + 1);
        }
    }

    private async Task Clear(BulletField field)
    {
        foreach (StandardBullet bullet in field.GetChildren().OfType<StandardBullet>())
        {
            bullet.BulletLogic.Input(new BulletLogic.Input.Miss());
        }
        await Frame();
    }

    private SignalAwaiter Frame() => TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
}
