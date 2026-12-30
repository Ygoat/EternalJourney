namespace EternalJourney.Enemy.Summoner;

using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Enemy.Base;
using EternalJourney.Enemy.Summoner.State;
using EternalJourney.Enemy.Standard;
using EternalJourney.Weapon.Standard;
using Godot;

/// <summary>
/// 召喚型ボスインターフェース
/// </summary>
public interface ISummonerEnemy : IStandardEnemy
{
    /// <summary>
    /// 盾を張って撃つ時間（秒）
    /// </summary>
    float GuardDuration { get; }

    /// <summary>
    /// 増援を呼ぶ時間（秒）
    /// </summary>
    float SummonDuration { get; }
}

/// <summary>
/// 召喚型ボス。移動・被弾は StandardEnemy のまま、盾と増援の時間割だけを持つ
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class SummonerEnemy : StandardEnemy, ISummonerEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ISummonerEnemyLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    [Export]
    public float GuardDuration { get; set; } = 7f;

    [Export]
    public float SummonDuration { get; set; } = 4.5f;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 盾
    /// </summary>
    [Node]
    public EnemyShield Shield { get; set; } = default!;

    /// <summary>
    /// 増援を呼ぶときの格納口の光
    /// </summary>
    [Node]
    public INode2D Portals { get; set; } = default!;
    #endregion Nodes

    private Tween? _portalTween;

    public override void Setup()
    {
        base.Setup();
        Logic = new SummonerEnemyLogic();
        Logic.Set(this as ISummonerEnemy);
        Binding = Logic.Bind();
    }

    public override void OnResolved()
    {
        base.OnResolved();
        Logic.Set(BattleRepo);
        Binding
            .OnOutput((in SummonerEnemyLogic.Output.StanceChanged output) =>
            {
                DamageTakenScale = output.DamageTakenScale;
                Shield.SetActive(output.Guarding);
                foreach (IStandardWeapon weapon in GetChildren().OfType<IStandardWeapon>())
                {
                    weapon.SetActive(output.Guarding);
                }
                _portalTween?.Kill();
                Portals.Visible = !output.Guarding;
                Portals.Modulate = new Color(1f, 1f, 1f, 0.5f);
            })
            .OnOutput((in SummonerEnemyLogic.Output.Called _) =>
            {
                _portalTween?.Kill();
                _portalTween = CreateTween();
                _portalTween.TweenMethod(Callable.From<float>(v => Portals.Modulate = new Color(1f, 1f, 1f, v)), 2f, 0.5f, 0.6f);
            });
        Logic.Start<SummonerEnemyState.Idle>();
    }

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);
        Logic.Input(new SummonerEnemyLogic.Input.PhysicsProcess(
            (float)delta * MoveSpeedFactor, Status.MaxDur > 0f ? Status.CurrentDur / Status.MaxDur : 0f));
    }

    public override void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle)
    {
        base.Spawn(spawnGlobalPosition, spawnGlobalAngle);
        Logic.Input(new SummonerEnemyLogic.Input.Spawned());
    }

    public override void RemoveSelf()
    {
        Logic.Input(new SummonerEnemyLogic.Input.Removed());
        base.RemoveSelf();
    }
}
