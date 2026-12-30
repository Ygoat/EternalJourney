namespace EternalJourney.Battle;

using Chickensoft.AutoInject;
using Chickensoft.Collections;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.BattleUI;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Crew.Domain;
using EternalJourney.SpSkillEffectArea;
using Godot;
/// <summary>
/// バトルインターフェース
/// </summary>
public interface IBattle : INode2D, IProvide<IBattleRepo>, IProvide<EntityTable>, IProvide<ICrewRepo>
{
    /// <summary>
    /// バトルリポジトリ
    /// </summary>
    IBattleRepo BattleRepo { get; }

    /// <summary>
    /// SPSスキルエリア
    /// </summary>
    ISpSkillEffectArea SPSkillEffectArea { get; }

    /// <summary>
    /// 戦うステージを決めて、バトルを初期化する
    /// </summary>
    void Initialize(StageDefinition stage);

    /// <summary>
    /// バトルを開始する（タイマー・物理プロセス開始）
    /// </summary>
    void StartBattle();
}

/// <summary>
/// バトルクラス
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Battle : Node2D, IBattle
{
    public override void _Notification(int what) => this.Notify(what);

    #region Save
    /// <summary>
    /// エンティティテーブル
    /// </summary>
    public EntityTable EntityTable { get; set; } = new EntityTable();

    /// <summary>
    /// エンティティテーブルプロバイダー
    /// </summary>
    /// <returns></returns>
    EntityTable IProvide<EntityTable>.Value() => EntityTable;
    #endregion Save

    #region Nodes
    /// <summary>
    /// バトルUI
    /// </summary>
    [Node]
    public IBattleUI BattleUI { get; set; } = default!;

    /// <summary>
    /// SPスキルエリア
    /// </summary>
    [Node]
    public ISpSkillEffectArea SPSkillEffectArea { get; set; } = default!;
    #endregion Nodes

    #region State
    /// <summary>
    /// バトルレポジトリ
    /// </summary>
    public IBattleRepo BattleRepo { get; set; } = default!;

    /// <summary>
    /// クルーレポジトリ
    /// </summary>
    public ICrewRepo CrewRepo { get; set; } = default!;
    #endregion State

    #region Provisions
    /// <summary>
    /// バトルレポジトリプロバイダー
    /// </summary>
    /// <returns></returns>
    IBattleRepo IProvide<IBattleRepo>.Value() => BattleRepo;

    /// <summary>
    /// クルーレポジトリプロバイダー
    /// </summary>
    ICrewRepo IProvide<ICrewRepo>.Value() => CrewRepo;
    #endregion Provisions

    #region Dependencies
    /// <summary>
    /// 進み具合リポジトリ
    /// </summary>
    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    public void Setup()
    {
        CrewRepo = new CrewRepo();

        SetPhysicsProcess(false);
    }

    /// <summary>
    /// 一時停止状態の購読
    /// </summary>
    private Chickensoft.Sync.Primitives.AutoValue<bool>.Binding? _pausedBinding;

    public void OnResolved()
    {
        // 船の種類と恒久強化は、試合の始めから掛かっている研究として渡す
        BattleRepo = new BattleRepo(ProgressRepo.Progress.Value.StartingBonus());
        this.Provide();

        // 研究・メニューなど、どれか1つでも一時停止を求めていればツリーを止める
        _pausedBinding = BattleRepo.Paused.Bind();
        _pausedBinding.OnValue(paused =>
        {
            if (IsInsideTree())
            {
                GetTree().Paused = paused;
            }
        });
    }

    public void Initialize(StageDefinition stage) => BattleRepo.SetStage(stage);

    public void StartBattle()
    {
        SetPhysicsProcess(true);
        BattleRepo.NotifyBattleStarted();
    }

    /// <summary>
    /// 敵の状態異常の時間を進める
    /// </summary>
    public void OnPhysicsProcess(double delta) => BattleRepo.Status.Advance((float)delta);

    public void OnExitTree()
    {
        // バトルを抜けたら一時停止を残さない（タイトルへ戻る・リザルトへ進む場合）
        _pausedBinding?.Dispose();
        if (GetTree() is SceneTree tree)
        {
            tree.Paused = false;
        }
        BattleRepo.Dispose();
        CrewRepo.Dispose();
    }
}
