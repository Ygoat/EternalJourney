namespace EternalJourney.Common.BaseFactory;

using System.Collections.Generic;
using Chickensoft.LogicBlocks;
using EternalJourney.Common.BaseFactory.State;
using EternalJourney.Cores.Pooling;
using EternalJourney.Cores.Utils;
using Godot;

/// <summary>
/// ベースファクトリインターフェース
/// オブジェクトプールを使用したファクトリの共通インターフェースを定義します
/// </summary>
/// <typeparam name="T">プールするオブジェクトの型（Node派生型）</typeparam>
public interface IBaseFactory<T> where T : Node
{
    /// <summary>
    /// プールされたオブジェクトのキュー
    /// </summary>
    Queue<T> ObjectQueue { get; }

    /// <summary>
    /// 最初に作っておく数（足りなくなったら1つずつ増やす）
    /// </summary>
    int PoolSize { get; set; }

    /// <summary>
    /// 作る数の上限（0 なら上限なし）
    /// </summary>
    int MaxPoolSize { get; set; }

    /// <summary>
    /// 今持っている数（使用中と待機中の合計）
    /// </summary>
    int CreatedCount { get; }

    /// <summary>
    /// 今使われている数
    /// </summary>
    int ActiveCount { get; }

    /// <summary>
    /// クールダウン待機時間（秒）
    /// </summary>
    float WaitTime { get; set; }
}


/// <summary>
/// ベースファクトリクラス
/// オブジェクトプーリングパターンを実装した汎用ファクトリ基底クラス
/// Godot のノードライフサイクルと統合し、効率的なオブジェクト再利用を実現します
///
/// 注意: ジェネリック型はChickensoftのイントロスペクションをサポートしないため、
/// [Meta]属性と AutoInject は使用していません
/// </summary>
/// <typeparam name="T">プールするオブジェクトの型（Node派生型）</typeparam>
public abstract partial class BaseFactory<T> : Node2D, IBaseFactory<T> where T : Node
{
    #region Exports
    /// <summary>
    /// 最初に作っておくオブジェクトの数。足りなくなったら1つずつ作り足すので、
    /// 持っている数は「同時に使った最大数」で止まる
    /// </summary>
    [Export]
    public int PoolSize { get; set; }

    /// <summary>
    /// 作る数の上限（0 なら上限なし）。同時に出す数を抑えたいもの（敵など）に設定する
    /// </summary>
    [Export]
    public int MaxPoolSize { get; set; }

    /// <summary>
    /// クールダウン待機時間（秒）
    /// </summary>
    [Export]
    public float WaitTime { get; set; } = 0.1f;

    /// <summary>
    /// 今持っている数（使用中と待機中の合計）
    /// </summary>
    public int CreatedCount { get; private set; }

    /// <summary>
    /// 今使われている数
    /// </summary>
    public int ActiveCount => CreatedCount - ObjectQueue.Count;

    /// <summary>
    /// プールされたオブジェクトのキュー（利用可能なオブジェクトを管理）
    /// </summary>
    public Queue<T> ObjectQueue { get; set; } = new Queue<T>();
    #endregion Exports

    #region Nodes
    /// <summary>
    /// タイマーノード（クールダウン管理用）
    /// </summary>
    protected Timer Timer { get; set; } = default!;
    #endregion Nodes

    #region State
    /// <summary>
    /// ファクトリロジック
    /// </summary>
    protected BaseFactoryLogic FactoryLogic { get; set; } = default!;

    /// <summary>
    /// ファクトリバインド
    /// </summary>
    protected LogicBlock.Binding FactoryBinding { get; set; } = default!;
    #endregion State

    #region Dependencies
    /// <summary>
    /// インスタンス化ユーティリティ（シーンのロードと生成を担当）
    /// </summary>
    protected IInstantiator Instantiator { get; set; } = default!;
    #endregion Dependencies

    /// <summary>
    /// 初期化処理
    /// </summary>
    public virtual void Initialize()
    {
        // Instantiatorの初期化
        Instantiator = new Instantiator(GetTree());

        // Timerノードの取得
        Timer = GetNode<Timer>("Timer");

        // ロジックの初期化
        FactoryLogic = new BaseFactoryLogic();
        FactoryBinding = FactoryLogic.Bind();
    }

    /// <summary>
    /// セットアップ処理（オブジェクトプールの初期化）
    /// 子クラスでオーバーライドして、シーンパスの指定とカスタム初期化を実装してください
    /// </summary>
    public virtual void Setup()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            ObjectQueue.Enqueue(CreateObject());
        }
    }

    /// <summary>
    /// シーンからオブジェクトを1つ作る
    /// </summary>
    private T CreateObject()
    {
        T obj = Instantiator.LoadAndInstantiate<T>(GetScenePath());
        // プールライフサイクルの設定
        SetupPoolableObject(obj);
        CreatedCount++;
        return obj;
    }

    /// <summary>
    /// ファクトリが破棄される時に、待機中のオブジェクトも解放する。
    /// 待機中のものはツリーに属さないため、ここで解放しないとメモリに残り続ける。
    /// （プールされた敵の武器もファクトリを持つので、ツリーから外れるだけの OnExitTree では解放しない）
    /// </summary>
    public virtual void OnPredelete()
    {
        foreach (T obj in ObjectQueue)
        {
            if (IsInstanceValid(obj))
            {
                obj.Free();
            }
        }
        ObjectQueue.Clear();
    }

    /// <summary>
    /// 解決後処理（タイマーの設定など）
    /// </summary>
    public virtual void OnResolved()
    {
        // タイマー設定
        Timer.OneShot = true;
        Timer.WaitTime = WaitTime;
        Timer.Timeout += OnTimeout;

        // ロジック出力ハンドラの設定
        FactoryBinding
            .OnOutput((in BaseFactoryLogic.Output.Generated _) =>
            {
                OnGenerated();
            })
            .OnOutput((in BaseFactoryLogic.Output.Cooling _) =>
            {
                StartTimer();
            });

        // ロジックの開始
        FactoryLogic.Start<BaseFactoryState.Ready>();
    }

    /// <summary>
    /// プールされるオブジェクトのシーンパスを取得
    /// 子クラスで必ず実装してください
    /// </summary>
    /// <returns>シーンファイルのパス</returns>
    protected abstract string GetScenePath();

    /// <summary>
    /// プール可能なオブジェクトのセットアップ
    /// オブジェクトがプールに返却される際のイベントハンドラを設定します
    /// </summary>
    /// <param name="obj">セットアップするオブジェクト</param>
    protected virtual void SetupPoolableObject(T obj)
    {
        // IPoolableインターフェースを実装している場合は自動的に処理されます
        // 追加のセットアップが必要な場合は子クラスでオーバーライドしてください
    }

    /// <summary>
    /// プールからオブジェクトを取得（待機中のものがなければ作り足す）
    /// </summary>
    /// <returns>取得したオブジェクト（上限まで使っている場合はnull）</returns>
    protected virtual T? AcquireFromPool()
    {
        if (!ObjectQueue.TryDequeue(out T? obj))
        {
            if (MaxPoolSize > 0 && CreatedCount >= MaxPoolSize)
            {
                return null;
            }
            obj = CreateObject();
        }

        // IPoolableインターフェースの OnAcquired を呼び出し
        if (obj is IPoolable poolable)
        {
            poolable.OnAcquired();
        }

        return obj;
    }

    /// <summary>
    /// プールにオブジェクトを返却
    /// </summary>
    /// <param name="obj">返却するオブジェクト</param>
    protected virtual void ReleaseToPool(T obj)
    {
        // IPoolableインターフェースの OnReleased を呼び出し
        if (obj is IPoolable poolable)
        {
            poolable.OnReleased();
        }

        // キューに返却
        ObjectQueue.Enqueue(obj);
    }

    /// <summary>
    /// プールに戻さずに解放する
    /// </summary>
    /// <param name="obj">使い終わったオブジェクト</param>
    protected void Discard(T obj)
    {
        CreatedCount--;
        // 戻ってきた通知の最中なので、フレームの終わりに解放する
        obj.QueueFree();
    }

    /// <summary>
    /// タイマータイムアウトイベント
    /// クールダウン完了をロジックに通知
    /// </summary>
    protected virtual void OnTimeout()
    {
        FactoryLogic.Input(new BaseFactoryLogic.Input.CoolDownComplete());
    }

    /// <summary>
    /// 生成リクエスト
    /// 子クラスから呼び出して生成を開始
    /// </summary>
    protected virtual void RequestGenerate()
    {
        FactoryLogic.Input(new BaseFactoryLogic.Input.Generate());
    }

    /// <summary>
    /// 生成完了時の処理
    /// 子クラスでオーバーライドして、実際の生成処理を実装してください
    /// </summary>
    protected virtual void OnGenerated()
    {
        // 子クラスで実装
    }

    /// <summary>
    /// クールダウン開始をロジックに通知
    /// </summary>
    protected virtual void StartCoolDown()
    {
        FactoryLogic.Input(new BaseFactoryLogic.Input.StartCoolDown());
    }

    /// <summary>
    /// タイマー開始
    /// </summary>
    protected virtual void StartTimer()
    {
        Timer.Start();
    }
}
