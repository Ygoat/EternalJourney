namespace EternalJourney.EnemyFactory;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Common.BaseFactory;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Enemy.Base;
using Godot;

/// <summary>
/// エネミーファクトリインターフェース
/// </summary>
public interface IEnemyFactory
{
    /// <summary>
    /// 今出ている数
    /// </summary>
    int ActiveCount { get; }

    /// <summary>
    /// 強化を掛けた敵を1体出す
    /// </summary>
    void SpawnEnemy(EnemyBuff buff);

    /// <summary>
    /// 隊形を組んだ集団を出す（offsets の数だけ出す）
    /// </summary>
    void SpawnGroup(EnemyBuff buff, IReadOnlyList<Vector2> offsets);

    /// <summary>
    /// 決まった位置へすぐに出す（分裂など。続けて呼んでも、間隔の制限を受けずすべて出る）
    /// </summary>
    void SpawnAt(EnemyBuff buff, IReadOnlyList<Vector2> offsets, Vector2 position);
}

/// <summary>
/// エネミーファクトリクラス（BaseFactoryを使用したリファクタリング版）
/// 重複コードを削減し、Godotエコシステムを活用した実装
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class EnemyFactory : BaseFactory<BaseEnemy>, IEnemyFactory
{
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>
    /// エネミーシーンリソース
    /// </summary>
    [Export]
    public Resource EnemyScene { get; set; } = default!;

    /// <summary>
    /// 同時に出せる数の上限（ボスのように少ししか出ないものは小さくする）
    /// </summary>
    [Export]
    public int PoolCount { get; set; } = 200;

    /// <summary>
    /// シーンパスの取得（BaseFactory抽象メソッドの実装）
    /// </summary>
    /// <returns>エネミーシーンのパス</returns>
    protected override string GetScenePath()
    {
        return EnemyScene?.ResourcePath ?? string.Empty;
    }

    /// <summary>
    /// プール可能なオブジェクトのセットアップ
    /// エネミーがプールに返却される際のイベントを設定
    /// </summary>
    /// <param name="obj">セットアップするエネミーオブジェクト</param>
    protected override void SetupPoolableObject(BaseEnemy obj)
    {
        base.SetupPoolableObject(obj);

        // Removedイベントをプールへの返却処理に接続
        obj.Removed += OnRemoved;
    }

    /// <summary>
    /// エネミーの出現間隔（秒、ファクトリごと）
    /// </summary>
    /// <summary>
    /// 連続で出すときの最短間隔（秒）。出現の頻度は EnemySpawnerLogic が決める
    /// </summary>
    public const float SPAWN_INTERVAL = 0.05f;

    /// <summary>
    /// 次に出す敵に掛ける強化
    /// </summary>
    private EnemyBuff _pendingBuff = EnemyBuff.None;

    /// <summary>
    /// 次に出す隊形（1体だけなら先頭のずれ 0）
    /// </summary>
    private IReadOnlyList<Vector2> _pendingOffsets = SINGLE;

    private static readonly Vector2[] SINGLE = { Vector2.Zero };

    /// <summary>
    /// セットアップ処理のオーバーライド
    /// </summary>
    public override void Setup()
    {
        // 先に作らず、必要になった分だけ作る（上限は PoolCount）
        PoolSize = 0;
        MaxPoolSize = PoolCount;
        WaitTime = SPAWN_INTERVAL;
        // 基底クラスの初期化を呼び出す
        base.Initialize();

        // 基底クラスのセットアップ（プール生成）
        base.Setup();
    }

    /// <summary>
    /// エネミーをスポーン（公開API）
    /// </summary>
    public void SpawnEnemy(EnemyBuff buff) => SpawnGroup(buff, SINGLE);

    public void SpawnGroup(EnemyBuff buff, IReadOnlyList<Vector2> offsets)
    {
        _pendingBuff = buff;
        _pendingOffsets = offsets.Count > 0 ? offsets : SINGLE;
        RequestGenerate();
    }

    /// <summary>
    /// 生成完了時の処理（BaseFactoryのオーバーライド）
    /// </summary>
    protected override void OnGenerated()
    {
        // エネミー生成（遅延実行）
        CallDeferred(nameof(DequeueAndSpawn));
    }

    /// <summary>
    /// キューからエネミーを取り出してスポーン
    /// プールからエネミーを取得してシーンツリーに追加し、スポーン処理を実行
    /// </summary>
    private void DequeueAndSpawn()
    {
        SpawnNow(_pendingBuff, _pendingOffsets, GlobalPosition);

        // クールダウン開始
        StartCoolDown();
    }

    public void SpawnAt(EnemyBuff buff, IReadOnlyList<Vector2> offsets, Vector2 position) =>
        // 当たり判定の処理中に呼ばれるので、フレームの終わりにツリーへ足す
        Callable.From(() => SpawnNow(buff, offsets, position)).CallDeferred();

    private void SpawnNow(EnemyBuff buff, IReadOnlyList<Vector2> offsets, Vector2 position)
    {
        for (int i = 0; i < offsets.Count; i++)
        {
            // プールからエネミーを取得
            BaseEnemy? enemy = AcquireFromPool();
            if (enemy == null)
            {
                break;
            }

            // シーンツリーに追加（Setup()が呼ばれる）
            AddChild(enemy);

            // 隊形と強化を掛けてからスポーン
            if (enemy is IBaseEnemy iEnemy)
            {
                iEnemy.SetFormation(offsets[i], i, offsets.Count);
                iEnemy.ApplyBuff(buff);
                iEnemy.Spawn(position + offsets[i], GlobalRotation);
            }
        }
    }

    private void OnRemoved(BaseEnemy enemy)
    {
        // プールに返却
        ReleaseToPool(enemy);
    }
}
