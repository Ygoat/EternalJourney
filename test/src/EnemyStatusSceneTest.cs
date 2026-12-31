namespace EternalJourney.Enemy;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Chickensoft.GoDotTest;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleEffects.State;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Repositories;
using EternalJourney.Enemy.Base;
using EternalJourney.Enemy.Base.State;
using EternalJourney.Enemy.Standard;
using Godot;
using Shouldly;

/// <summary>
/// 敵のシーンでの状態異常と掛け合わせ
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1001", Justification = "Cleanup で解放する")]
public class EnemyStatusSceneTest : TestClass
{
    public EnemyStatusSceneTest(Node testScene) : base(testScene) { }

    private BattleRepo _repo = default!;
    private AppRepo _appRepo = default!;
    private BossSceneTestHost _host = default!;
    private BossSceneTestShip _ship = default!;
    private StandardEnemy _enemy = default!;

    private readonly List<StatusReaction> _reactions = new();

    [Setup]
    public async Task Setup()
    {
        _repo = new BattleRepo();
        _appRepo = new AppRepo();
        _host = new BossSceneTestHost { BattleRepo = _repo, AppRepo = _appRepo };
        _ship = new BossSceneTestShip();
        _host.EntityTable.Set(0, _ship);
        _enemy = GD.Load<PackedScene>("res://src/enemy/01_NormalEnemy.tscn").Instantiate<StandardEnemy>();
        _host.AddChild(_enemy);
        TestScene.AddChild(_host);
        await Frames(1);
        _enemy.ApplyBuff(new EnemyBuff(100f, 0f, 1));
        _enemy.Spawn(new Vector2(200f, 200f), 0f);
        _reactions.Clear();
        _repo.Status.ReactionTriggered += (_, reaction, _) => _reactions.Add(reaction);
    }

    [Cleanup]
    public void Cleanup()
    {
        _host.Free();
        _ship.Free();
        _repo.Dispose();
        _appRepo.Dispose();
    }

    private StatusHolder Status => _repo.Status.Of(_enemy)!;

    /// <summary>
    /// 属性を Lv3 まで溜める（1回で溜まりきらないので、続けて当てる）
    /// </summary>
    private void Raise(StatusElement element, int slot, params StandardEnemy[] others)
    {
        for (int i = 0; i < 60 && Status.LevelOf(element) < 3; i++)
        {
            foreach (StandardEnemy enemy in others.Append(_enemy))
            {
                _repo.Status.Of(enemy)!.Hit(new StatusHit(slot, element, 20f, 1f, 1f));
            }
            _repo.Status.Advance(1f / 60f);
        }
        Status.LevelOf(element).ShouldBe(3);
    }

    /// <summary>
    /// 掛け合わせでは倒れない敵にする（ボスは、最大 HP に対する割合のダメージが小さい）
    /// </summary>
    private void Toughen(StandardEnemy enemy) => _repo.Status.Register(enemy, isBoss: true);

    /// <summary>
    /// 近くにもう1体出す
    /// </summary>
    private StandardEnemy SpawnOther()
    {
        var other = GD.Load<PackedScene>("res://src/enemy/01_NormalEnemy.tscn").Instantiate<StandardEnemy>();
        _host.AddChild(other);
        other.ApplyBuff(new EnemyBuff(100f, 0f, 1));
        other.Spawn(new Vector2(260f, 200f), 0f);
        return other;
    }

    /// <summary>
    /// 命中した武器の属性が溜まり、時間が進むとダメージを受ける
    /// </summary>
    [Test]
    public void HitByElementalWeaponCorrodes()
    {
        _enemy.TakeDamage(1f, DamageKind.Spray, new WeaponSource(WeaponType.Toxic, 0));
        Status.LevelOf(StatusElement.Corrosion).ShouldBe(1);
        _enemy.IsConfused.ShouldBeFalse();

        float before = _enemy.Status.CurrentDur;
        _repo.Status.Advance(StatusConfigReader.Load().Effects.CorrosionTickInterval + 0.01f);
        _enemy.Status.CurrentDur.ShouldBeLessThan(before);
        _repo.DamageReport.Shares.ShouldContain(share => share.Name == "腐食");
    }

    [Test]
    public void DebugTextListsGaugesAndReactions()
    {
        BaseEnemyLogic.DebugTextOf(Status).ShouldBe("");
        Raise(StatusElement.Freeze, 1);
        _repo.Status.InfectByBullet(_enemy, _enemy, new[] { new StatusPayload(StatusElement.Shock, 1f) });
        Status.Stop(2f);
        string text = BaseEnemyLogic.DebugTextOf(Status);
        text.ShouldContain("枠2:凍結");
        text.ShouldContain("伝染:感電");
        text.ShouldContain("停止 2.0s");
    }

    [Test]
    public void WeaponWithoutElementLeavesNoStatus()
    {
        _enemy.TakeDamage(1f, DamageKind.Laser, new WeaponSource(WeaponType.Laser, 0));
        System.Enum.GetValues<StatusElement>().ShouldAllBe(element => Status.LevelOf(element) == 0);
    }

    /// <summary>
    /// 停止している間は進まず、解けるとまた進む
    /// </summary>
    [Test]
    public async Task StoppedEnemyDoesNotMove()
    {
        _enemy.ApplyBuff(new EnemyBuff(100f, 1f, 1));
        Status.Stop(0.5f);
        await Frames(2);
        Vector2 at = _enemy.GlobalPosition;
        await Frames(5);
        _enemy.GlobalPosition.ShouldBe(at);
        _repo.Status.Advance(0.6f);
        await Frames(5);
        _enemy.GlobalPosition.ShouldNotBe(at);
    }

    /// <summary>
    /// 両方の属性が Lv3 になった時に1回だけ起爆し、ダメージを受ける
    /// </summary>
    [Test]
    public void BothElementsAtTheTopDetonateOnce()
    {
        Toughen(_enemy);
        Raise(StatusElement.Freeze, 0);
        _reactions.ShouldBeEmpty();
        float before = _enemy.Status.CurrentDur;
        Raise(StatusElement.Burn, 1);
        for (int i = 0; i < 60; i++)
        {
            _repo.Status.Advance(1f / 60f);
        }
        _reactions.ShouldBe(new[] { StatusReaction.ThermalShock });
        _enemy.Status.CurrentDur.ShouldBeLessThan(before);
    }

    /// <summary>
    /// 雑魚は、熱衝撃の最大 HP に対する割合のダメージで倒れ、そのダメージは掛け合わせの分に数える
    /// </summary>
    [Test]
    public async Task ThermalShockDefeatsTheSmallFry()
    {
        int destroyed = 0;
        _repo.EnemyDestroyed += _ => destroyed++;
        float health = _enemy.Status.CurrentDur;
        Raise(StatusElement.Freeze, 0);
        Status.Hit(new StatusHit(1, StatusElement.Burn, 1000f, 1f, 1f));
        _repo.Status.Advance(1f / 60f);
        await Frames(2);
        destroyed.ShouldBe(1);
        _repo.DamageReport.ReactionDamage.ShouldBe(health, 0.01f);
        _host.AddChild(_enemy);
    }

    /// <summary>
    /// 停止している敵は、武器のダメージを多く受ける
    /// </summary>
    [Test]
    public void HaltedEnemyTakesMoreWeaponDamage()
    {
        float Hit()
        {
            float before = _enemy.Status.CurrentDur;
            _enemy.TakeDamage(1f, DamageKind.Laser, new WeaponSource(WeaponType.Laser, 0));
            return before - _enemy.Status.CurrentDur;
        }
        float plain = Hit();
        Status.Stop(1f);
        Hit().ShouldBe(plain * StatusConfigReader.Load().Reactions.Halt.DamageTaken, plain * 0.01f);
    }

    [Test]
    public async Task EnemyDiesWithStatusAndComesBackClean()
    {
        int destroyed = 0;
        _repo.EnemyDestroyed += _ => destroyed++;
        Raise(StatusElement.Freeze, 0);
        _enemy.Modulate.ShouldNotBe(Colors.White);

        _enemy.TakeDamage(1e6f, DamageKind.Laser);
        // 倒れたことは次の物理フレームで伝わる。それまでに当たっても、同じ敵が2回倒されることはない
        _enemy.TakeDamage(1f, DamageKind.Laser);
        _enemy.TakeStatusDamage(new StatusDamage(1f, Element: StatusElement.Corrosion));

        await Frames(2);
        destroyed.ShouldBe(1);
        _enemy.IsInsideTree().ShouldBeFalse();
        _repo.Status.Of(_enemy).ShouldBeNull();
        _enemy.Modulate.ShouldBe(Colors.White);
        _enemy.MoveSpeedFactor.ShouldBe(1f);
        _host.AddChild(_enemy);
    }

    /// <summary>
    /// 状態異常のダメージで倒れても、ふつうに倒した時と同じに数える
    /// </summary>
    [Test]
    public async Task EnemyKilledByStatusDamageCountsAsDestroyed()
    {
        int destroyed = 0;
        _repo.EnemyDestroyed += _ => destroyed++;
        _enemy.TakeStatusDamage(new StatusDamage(1e6f, Element: StatusElement.Corrosion));
        await Frames(2);
        destroyed.ShouldBe(1);
        _enemy.IsInsideTree().ShouldBeFalse();
        _host.AddChild(_enemy);
    }

    /// <summary>
    /// 進化「腐食の連鎖」: 腐食したまま倒した敵から、まわりへ広がる
    /// </summary>
    [Test]
    public async Task PlagueSpreadsCorrosionFromTheDefeated()
    {
        StatusHolder near = _repo.Status.Of(SpawnOther())!;
        Raise(StatusElement.Corrosion, 0);

        _repo.SetBuff("test", new BattleBuff { Bonus = new ResearchBonus { Evolutions = default(EvolutionStages).Up(Evolution.Plague) } });
        _enemy.TakeDamage(1e6f, DamageKind.Laser);
        await Frames(2);
        near.LevelOf(StatusElement.Corrosion).ShouldBeGreaterThan(0);
        _host.AddChild(_enemy);
    }

    /// <summary>
    /// 同じ掛け合わせの文字は続けて出さず、別の掛け合わせはすぐに出す
    /// </summary>
    [Test]
    public void ReactionTextIsThrottledPerType()
    {
        var logic = new BattleEffectsLogic();
        logic.Set<IBattleRepo>(_repo);
        logic.Set<IAppRepo>(_appRepo);
        var texts = new List<string>();
        using (var binding = logic.Bind())
        {
            binding.OnOutput((in BattleEffectsLogic.Output.ShowReaction o) => texts.Add(o.Text));
            logic.Start<BattleEffectsState.Active>();
            StandardEnemy other = SpawnOther();
            Toughen(_enemy);
            Toughen(other);
            Raise(StatusElement.Freeze, 0, other);
            Raise(StatusElement.Burn, 1, other);
            // 2体で同時に起きても、文字は1つ
            _reactions.Count(reaction => reaction == StatusReaction.ThermalShock).ShouldBe(2);
            string.Join("・", texts).ShouldBe("熱衝撃");
            Raise(StatusElement.ArmorBreak, 2);
            for (int i = 0; i < 150; i++)
            {
                _repo.Status.Advance(1f / 60f);
            }
            string.Join("・", texts).ShouldBe("熱衝撃・延焼・粉砕");
        }
        logic.Dispose();
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
        {
            await TestScene.ToSignal(TestScene.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
