namespace EternalJourney.PickupFactory;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.BaseFactory;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Enemy.Base;
using EternalJourney.Pickup;
using Godot;

/// <summary>
/// 回収物ファクトリクラス
/// 敵の撃破位置に、敵に応じた量の回収物（スクラップ・エナジーコア・リペアコア）を落とす（プール運用）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class PickupFactory : BaseFactory<Pickup>
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 回収物のシーン
    /// </summary>
    [Export]
    public PackedScene PickupScene { get; set; } = default!;

    /// <summary>
    /// 落とす種類
    /// </summary>
    [Export]
    public PickupKind Kind { get; set; }
    #endregion Exports

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    /// <summary>
    /// シーンパスの取得（BaseFactory抽象メソッドの実装）
    /// </summary>
    protected override string GetScenePath() => PickupScene?.ResourcePath ?? string.Empty;

    /// <summary>
    /// プール可能なオブジェクトのセットアップ
    /// </summary>
    protected override void SetupPoolableObject(Pickup obj)
    {
        base.SetupPoolableObject(obj);

        // Removedイベントをプールへの返却処理に接続
        obj.Removed += OnRemoved;
    }

    /// <summary>
    /// セットアップ処理（プール生成）
    /// </summary>
    public override void Setup()
    {
        base.Initialize();
        base.Setup();
    }

    /// <summary>
    /// 解決後処理（敵撃破イベントの購読）
    /// </summary>
    public override void OnResolved()
    {
        base.OnResolved();
        BattleRepo.EnemyDestroyed += OnEnemyDestroyed;
    }

    /// <summary>
    /// ツリー離脱時の後処理
    /// </summary>
    public void OnExitTree()
    {
        BattleRepo.EnemyDestroyed -= OnEnemyDestroyed;
    }

    /// <summary>
    /// 敵撃破時：敵に応じた量を、撃破位置に落とす
    /// </summary>
    private void OnEnemyDestroyed(IBaseEnemy enemy)
    {
        Vector2 position = enemy.GlobalPosition;
        IReadOnlyList<LootPiece> pieces = EnemyLoot.Drops(
            Kind, enemy.Species, enemy.IsBoss, BattleRepo.Research.Value.RepairDropRate, BattleRepo.Roll);
        if (pieces.Count == 0)
        {
            return;
        }
        // 物理クエリのフラッシュ中にツリーを変更できないため遅延させる
        Callable.From(() => Drop(position, pieces)).CallDeferred();
    }

    /// <summary>
    /// 指定位置に回収物を落とす
    /// </summary>
    private void Drop(Vector2 globalPosition, IReadOnlyList<LootPiece> pieces)
    {
        foreach (LootPiece piece in pieces)
        {
            Pickup? pickup = AcquireFromPool();
            if (pickup == null)
            {
                return;
            }

            // シーンツリーに追加（初回のみSetup()/OnResolved()が呼ばれる）
            AddChild(pickup);
            pickup.Drop(globalPosition, piece, new Vector2((float)GD.RandRange(-1.0, 1.0), (float)GD.RandRange(-1.0, 1.0)));
        }
    }

    /// <summary>
    /// 除去イベントハンドラ
    /// </summary>
    private void OnRemoved(Pickup pickup)
    {
        ReleaseToPool(pickup);
    }
}
