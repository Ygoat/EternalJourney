namespace EternalJourney.Bullet.Standard.State;

using System.Threading.Tasks;
using Chickensoft.AutoInject;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Bullet.Base;
using EternalJourney.Bullet.Strategies.Collision;
using EternalJourney.Common.Traits;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Enemy.Base;
using Godot;
using Shouldly;

public class BulletLogicAreaTest : TestClass
{
    public BulletLogicAreaTest(Node testScene) : base(testScene) { }

    [Test]
    public void OnlyBulletsFarFromScreenAreOutOfArea()
    {
        var area = new Rect2(0f, 0f, 720f, 1280f);
        BulletLogic.IsOutOfArea(area, new Vector2(360f, 640f)).ShouldBeFalse();
        // 画面外に出現した敵が撃った直後の弾は残す
        BulletLogic.IsOutOfArea(area, new Vector2(-200f, 640f)).ShouldBeFalse();
        BulletLogic.IsOutOfArea(area, new Vector2(-BulletLogic.OUT_OF_AREA_MARGIN - 1f, 640f)).ShouldBeTrue();
        BulletLogic.IsOutOfArea(area, new Vector2(360f, 5000f)).ShouldBeTrue();
    }

    private static BulletLogic Fly(BattleRepo repo, BaseBullet bullet)
    {
        var logic = new BulletLogic();
        logic.Set<IBattleRepo>(repo);
        logic.Set<IBaseBullet>(bullet);
        logic.Start<BulletState.EmitWait>();
        logic.Input(new BulletLogic.Input.Emit(Vector2.Zero, 0f));
        logic.State.ShouldBeOfType<BulletState.InFlight>();
        return logic;
    }

    /// <summary>
    /// 1つの弾を撃って戻すのを繰り返し、最後に撃ったときの1フレームの移動距離を返す
    /// </summary>
    private async Task<float> StepAfterReuse(BattleRepo repo, bool isPlayer, int shots)
    {
        StandardBullet bullet = GD.Load<PackedScene>("res://src/bullet/01_NormalBullet.tscn").Instantiate<StandardBullet>();
        using var appRepo = new AppRepo();
        bullet.FakeDependency<IAppRepo>(appRepo);
        bullet.FakeDependency<IBattleRepo>(repo);
        bullet.IsPlayerOwned = isPlayer;
        float step = 0f;
        for (int i = 0; i < shots; i++)
        {
            bullet.OnAcquired();
            TestScene.AddChild(bullet);
            bullet.Emit(new Vector2(100f, 100f), 0f);
            Vector2 before = bullet.GlobalPosition;
            bullet.OnPhysicsProcess(1.0 / 60.0);
            step = bullet.GlobalPosition.DistanceTo(before);
            // 飛翔を終わらせる。除去は遅延呼び出しなので、ツリーから外れるまで1フレーム待つ
            bullet.BulletLogic.Input(new BulletLogic.Input.Miss());
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.ProcessFrame);
            bullet.GetParent().ShouldBeNull();
        }
        bullet.QueueFree();
        return step;
    }

    [Test]
    public async Task SpeedBuffIsForPlayerBulletsAndDoesNotStackByReuse()
    {
        using var repo = new BattleRepo();
        float normal = await StepAfterReuse(repo, isPlayer: true, shots: 1);
        normal.ShouldBeGreaterThan(0f);

        repo.SetBuff("Test", new BattleBuff { BulletSpeed = 0.32f });
        (await StepAfterReuse(repo, isPlayer: true, shots: 1)).ShouldBe(normal * 1.32f, 0.01f);
        // 使い回しても速くなり続けない
        (await StepAfterReuse(repo, isPlayer: true, shots: 5)).ShouldBe(normal * 1.32f, 0.01f);
        // 敵の弾は速くならない
        (await StepAfterReuse(repo, isPlayer: false, shots: 5)).ShouldBe(normal, 0.01f);
    }

    [Test]
    public void PiercingBulletStopsAtShipButGoesThroughEnemies()
    {
        using var repo = new BattleRepo();
        var bullet = new BaseBullet { Status = new Status { MaxDur = 10f, CurrentDur = 10f } };
        var enemy = new BaseEnemy();

        // 敵に当たっても、耐久が残っていれば飛び続ける
        BulletLogic logic = Fly(repo, bullet);
        logic.Input(new BulletLogic.Input.EnemyHit(enemy));
        logic.State.ShouldBeOfType<BulletState.InFlight>();
        // 船に当たったら、耐久が残っていても消える
        logic.Input(new BulletLogic.Input.TargetHit());
        logic.State.ShouldBeOfType<BulletState.EmitWait>();
        logic.Dispose();

        // 爆発弾は、その場で爆発する
        bullet.CollisionStrategy = new ExplosionCollisionStrategy();
        logic = Fly(repo, bullet);
        logic.Input(new BulletLogic.Input.TargetHit());
        logic.State.ShouldBeOfType<BulletState.Blast>();
        logic.Dispose();
        enemy.Free();
        bullet.Free();
    }
}
