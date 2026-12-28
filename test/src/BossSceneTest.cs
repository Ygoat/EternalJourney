namespace EternalJourney.Enemy;

using System.Linq;
using System.Threading.Tasks;
using Chickensoft.AutoInject;
using Chickensoft.Collections;
using Chickensoft.GoDotTest;
using Chickensoft.Introspection;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Crew.Domain;
using EternalJourney.Enemy.Citadel;
using EternalJourney.Ship;
using Godot;
using Shouldly;

/// <summary>
/// 部位破壊型ボスのシーン（本体と砲台のつながり）
/// </summary>
public class BossSceneTest : TestClass
{
    public BossSceneTest(Node testScene) : base(testScene) { }

    [Test]
    public async Task CitadelGaugeIsTheSumOfItsPartsAndPartsComeBack()
    {
        using var repo = new BattleRepo();
        var boss = GD.Load<PackedScene>("res://src/enemy/13_CitadelBoss.tscn").Instantiate<CitadelEnemy>();
        CitadelPart[] parts = boss.GetChildren().OfType<CitadelPart>().ToArray();
        parts.Length.ShouldBe(2);
        using var appRepo = new AppRepo();
        var host = new BossSceneTestHost { BattleRepo = repo, AppRepo = appRepo };
        // 敵が狙う相手（ツリーには入れない）
        var ship = new BossSceneTestShip();
        host.EntityTable.Set(0, ship);
        host.AddChild(boss);
        TestScene.AddChild(host);
        await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);

        boss.ApplyBuff(new EnemyBuff(2f, 1f, EnemyBuff.ALL_GUNS));
        boss.Spawn(Vector2.Zero, 0f);
        float full = parts.Sum(part => part.Status.MaxDur);
        boss.PartsMaxDur.ShouldBe(full);
        boss.PartsDur.ShouldBe(full);
        boss.DamageTakenScale.ShouldBeLessThan(0.2f);

        parts[0].Status.CurrentDur = 0f;
        await Frames(3);
        parts[0].IsBroken.ShouldBeTrue();
        parts[0].CollisionLayer.ShouldBe(0u);
        boss.PartsDur.ShouldBe(parts[1].Status.CurrentDur);
        boss.DamageTakenScale.ShouldBeLessThan(0.2f);
        parts[1].Status.CurrentDur = -5f;
        await Frames(3);
        boss.PartsDur.ShouldBe(0f);
        boss.DamageTakenScale.ShouldBe(1f);

        // プールから出直すと、砲台も元に戻る
        boss.RemoveSelf();
        boss.ApplyBuff(new EnemyBuff(3f, 1f, EnemyBuff.ALL_GUNS));
        boss.Spawn(Vector2.Zero, 0f);
        await Frames(2);
        parts.ShouldAllBe(part => !part.IsBroken && part.CollisionLayer != 0u);
        boss.PartsDur.ShouldBe(full * 1.5f, 0.1f);
        boss.DamageTakenScale.ShouldBeLessThan(0.2f);
        host.Free();
        ship.Free();
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}

/// <summary>
/// ボスのシーンに依存を渡す親
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BossSceneTestHost : Node2D, IProvide<IBattleRepo>, IProvide<IAppRepo>, IProvide<ICrewRepo>, IProvide<EntityTable<int>>
{
    public override void _Notification(int what) => this.Notify(what);

    public IBattleRepo BattleRepo { get; set; } = default!;

    public IAppRepo AppRepo { get; set; } = default!;

    IBattleRepo IProvide<IBattleRepo>.Value() => BattleRepo;

    IAppRepo IProvide<IAppRepo>.Value() => AppRepo;

    private readonly CrewRepo _crewRepo = new();

    ICrewRepo IProvide<ICrewRepo>.Value() => _crewRepo;

    public EntityTable<int> EntityTable { get; } = new();

    EntityTable<int> IProvide<EntityTable<int>>.Value() => EntityTable;

    public void OnReady() => this.Provide();
}

/// <summary>
/// 狙われるだけの船
/// </summary>
public partial class BossSceneTestShip : Ship
{
    public override Vector2 AimPointFrom(Vector2 from) => new(360f, 640f);
}
