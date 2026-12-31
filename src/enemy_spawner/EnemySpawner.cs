namespace EternalJourney.EnemySpawner;

using System;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.EnemyFactory;
using EternalJourney.EnemySpawner.State;
using Godot;

/// <summary>
/// エネミースポナーインターフェース
/// </summary>
public interface IEnemySpawner : INode2D, IProvide<IEnemySpawner>
{
    /// <summary>
    /// 出現位置を画面の周りに沿って動かす経路
    /// </summary>
    public IPathFollow2D PathFollow2D { get; set; }
}

/// <summary>
/// エネミースポナー。何を・いつ出すかは EnemySpawnerLogic が決め、ここでは対応するファクトリに出現を頼むだけ
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class EnemySpawner : Node2D, IEnemySpawner
{
    public override void _Notification(int what) => this.Notify(what);

    #region  Nodes
    [Node]
    public IPathFollow2D PathFollow2D { get; set; } = default!;

    [Node]
    public IEnemyFactory NormalEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory SineWaveEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory HomingEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory StopAndGoEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory OrbitEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory SwarmEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory KamikazeEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory HeavyEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory ColumnEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory GuardianEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory SquadEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory SplitterEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory FragmentEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory LancerEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory LeechEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory GatlerEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory BatteryEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory RunnerEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory SpiralEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory BulwarkEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory RegeneratorEnemyFactory { get; set; } = default!;

    /// <summary>
    /// ボスのファクトリ（画面上の外に置く）
    /// </summary>
    [Node]
    public IEnemyFactory BossEnemyFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory BarrageBossFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory SummonerBossFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory CitadelBossFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory BurnerBossFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory MinerBossFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory PrismBossFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory StormBossFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory ReaperBossFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory PlagueBossFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory CannonBossFactory { get; set; } = default!;

    [Node]
    public IEnemyFactory EmperorBossFactory { get; set; } = default!;
    #endregion  Nodes

    #region State
    public IEnemySpawnerLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 脅威の時間の進み方の倍率（確認用。1 で通常）
    /// </summary>
    [Export]
    public float ThreatTimeScale { get; set; } = 1f;
    #endregion Exports

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    #region Provisions
    IEnemySpawner IProvide<IEnemySpawner>.Value() => this;
    #endregion Provisions

    public void Initialize()
    {
        this.Provide();
    }

    public void Setup()
    {
        Logic = new EnemySpawnerLogic();
        Binding = Logic.Bind();
        SetPhysicsProcess(false);
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Logic.Set(new Random());
        Binding
            .OnOutput((in EnemySpawnerLogic.Output.SpawnEnemy output) => FactoryOf(output.Kind).SpawnGroup(output.Buff, output.Offsets))
            .OnOutput((in EnemySpawnerLogic.Output.SpawnSplit output) => FactoryOf(output.Kind).SpawnAt(output.Buff, output.Offsets, output.Position))
            .OnOutput((in EnemySpawnerLogic.Output.SpawnBoss output) => BossFactoryOf(output.Kind).SpawnEnemy(output.Buff));
        Logic.Start<EnemySpawnerState.Standby>();
        SetPhysicsProcess(true);
    }

    public void OnPhysicsProcess(double delta)
    {
        // Path2D経路上の進行度を更新（出現位置を画面の周りで動かす）
        PathFollow2D.ProgressRatio += (float)delta;
        Logic.Input(new EnemySpawnerLogic.Input.PhysicsProcess((float)delta * ThreatTimeScale, CountAlive()));
    }

    private static readonly EnemyKind[] _kinds = Enum.GetValues<EnemyKind>();

    /// <summary>
    /// 今いる雑魚の数
    /// </summary>
    private int CountAlive()
    {
        int count = 0;
        foreach (EnemyKind kind in _kinds)
        {
            count += FactoryOf(kind).ActiveCount;
        }
        return count;
    }

    private IEnemyFactory FactoryOf(EnemyKind kind) => kind switch
    {
        EnemyKind.SineWave => SineWaveEnemyFactory,
        EnemyKind.StopAndGo => StopAndGoEnemyFactory,
        EnemyKind.Homing => HomingEnemyFactory,
        EnemyKind.Orbit => OrbitEnemyFactory,
        EnemyKind.Swarm => SwarmEnemyFactory,
        EnemyKind.Kamikaze => KamikazeEnemyFactory,
        EnemyKind.Heavy => HeavyEnemyFactory,
        EnemyKind.Column => ColumnEnemyFactory,
        EnemyKind.Guardian => GuardianEnemyFactory,
        EnemyKind.Squad => SquadEnemyFactory,
        EnemyKind.Splitter => SplitterEnemyFactory,
        EnemyKind.Fragment => FragmentEnemyFactory,
        EnemyKind.Lancer => LancerEnemyFactory,
        EnemyKind.Leech => LeechEnemyFactory,
        EnemyKind.Gatler => GatlerEnemyFactory,
        EnemyKind.Battery => BatteryEnemyFactory,
        EnemyKind.Runner => RunnerEnemyFactory,
        EnemyKind.Spiral => SpiralEnemyFactory,
        EnemyKind.Bulwark => BulwarkEnemyFactory,
        EnemyKind.Regenerator => RegeneratorEnemyFactory,
        _ => NormalEnemyFactory,
    };

    private IEnemyFactory BossFactoryOf(BossKind kind) => kind switch
    {
        BossKind.Barrage => BarrageBossFactory,
        BossKind.Summoner => SummonerBossFactory,
        BossKind.Citadel => CitadelBossFactory,
        BossKind.Burner => BurnerBossFactory,
        BossKind.Miner => MinerBossFactory,
        BossKind.Prism => PrismBossFactory,
        BossKind.Storm => StormBossFactory,
        BossKind.Reaper => ReaperBossFactory,
        BossKind.Plague => PlagueBossFactory,
        BossKind.Cannon => CannonBossFactory,
        BossKind.Emperor => EmperorBossFactory,
        _ => BossEnemyFactory,
    };

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
