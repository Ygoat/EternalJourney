namespace EternalJourney.Enemy.Regenerator.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

/// <summary>
/// 再生型の修復のロジックインターフェース
/// </summary>
public interface IRegeneratorEnemyLogic : ILogicBlock;

/// <summary>
/// 再生型の修復のロジック。傷ついている間、最大耐久の決まった割合だけ直り続ける
/// （移動・被弾は StandardEnemyLogic が受け持つ）
/// </summary>
[Meta]
public partial class RegeneratorEnemyLogic : LogicBlock, IRegeneratorEnemyLogic
{
    public RegeneratorEnemyLogic()
    {
        // ステートを事前確保
        Set(new RegeneratorEnemyState.Idle());
        Set(new RegeneratorEnemyState.Whole());
        Set(new RegeneratorEnemyState.Mending());
    }

    /// <summary>
    /// 1秒に直る量（最大耐久に対する割合）
    /// </summary>
    public const float RATE = 0.05f;

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 出現した
        /// </summary>
        public readonly record struct Spawned;

        /// <summary>
        /// いなくなった（撃破）
        /// </summary>
        public readonly record struct Removed;

        /// <summary>
        /// 物理フレーム
        /// </summary>
        /// <param name="Delta">経過時間（秒）</param>
        /// <param name="CurrentDur">残り耐久</param>
        /// <param name="MaxDur">最大耐久</param>
        public readonly record struct PhysicsProcess(float Delta, float CurrentDur, float MaxDur);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 修復の始まりと終わり
        /// </summary>
        public readonly record struct MendingChanged(bool Active);

        /// <summary>
        /// 直った（直したあとの耐久）
        /// </summary>
        public readonly record struct Mended(float CurrentDur);
    }
}

/// <summary>
/// 再生型の修復の状態定義
/// </summary>
[StateDiagram]
public abstract partial record RegeneratorEnemyState : LogicBlockState
{
    /// <summary>
    /// 出現待ち
    /// </summary>
    public record Idle : RegeneratorEnemyState, IGet<RegeneratorEnemyLogic.Input.Spawned>
    {
        public Type On(in RegeneratorEnemyLogic.Input.Spawned input) => To<Whole>();
    }

    /// <summary>
    /// 傷がない
    /// </summary>
    public record Whole : RegeneratorEnemyState,
        IGet<RegeneratorEnemyLogic.Input.PhysicsProcess>, IGet<RegeneratorEnemyLogic.Input.Removed>
    {
        public Type On(in RegeneratorEnemyLogic.Input.PhysicsProcess input) =>
            input.CurrentDur < input.MaxDur ? To<Mending>() : ToSelf();

        public Type On(in RegeneratorEnemyLogic.Input.Removed input) => To<Idle>();
    }

    /// <summary>
    /// 傷を直している
    /// </summary>
    public record Mending : RegeneratorEnemyState,
        IGet<RegeneratorEnemyLogic.Input.PhysicsProcess>, IGet<RegeneratorEnemyLogic.Input.Removed>
    {
        public Mending()
        {
            this.OnEnter(() => Output(new RegeneratorEnemyLogic.Output.MendingChanged(true)));
            this.OnExit(() => Output(new RegeneratorEnemyLogic.Output.MendingChanged(false)));
        }

        public Type On(in RegeneratorEnemyLogic.Input.PhysicsProcess input)
        {
            // 耐久が尽きたあとは直さない（撃破の処理に任せる）
            if (input.CurrentDur <= 0f)
            {
                return ToSelf();
            }
            float mended = Math.Min(input.MaxDur, input.CurrentDur + (input.MaxDur * RegeneratorEnemyLogic.RATE * input.Delta));
            Output(new RegeneratorEnemyLogic.Output.Mended(mended));
            return mended >= input.MaxDur ? To<Whole>() : ToSelf();
        }

        public Type On(in RegeneratorEnemyLogic.Input.Removed input) => To<Idle>();
    }
}
