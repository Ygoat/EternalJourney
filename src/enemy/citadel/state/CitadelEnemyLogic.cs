namespace EternalJourney.Enemy.Citadel.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

/// <summary>
/// 部位破壊型ボスのロジックインターフェース
/// </summary>
public interface ICitadelEnemyLogic : ILogicBlock;

/// <summary>
/// 部位破壊型ボスのロジック。砲台が1つでも残っている間は、本体にほとんどダメージが通らない。
/// すべて壊れると炉心がむき出しになり、本体の砲で反撃を始める（移動・被弾は StandardEnemyLogic が受け持つ）
/// </summary>
[Meta]
public partial class CitadelEnemyLogic : LogicBlock, ICitadelEnemyLogic
{
    public CitadelEnemyLogic()
    {
        // ステートを事前確保
        Set(new CitadelEnemyState.Idle());
        Set(new CitadelEnemyState.Armored());
        Set(new CitadelEnemyState.Exposed());
    }

    /// <summary>
    /// 砲台が残っている間に、本体が受けるダメージの倍率
    /// </summary>
    public const float ARMORED_SCALE = 0.08f;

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
        /// 砲台が壊れた
        /// </summary>
        /// <param name="Left">残っている砲台の数</param>
        public readonly record struct PartBroken(int Left);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 装甲の変化
        /// </summary>
        /// <param name="Exposed">炉心がむき出しか</param>
        /// <param name="DamageTakenScale">本体が受けるダメージの倍率</param>
        public readonly record struct ArmorChanged(bool Exposed, float DamageTakenScale);
    }
}

/// <summary>
/// 部位破壊型ボスの状態定義
/// </summary>
[StateDiagram]
public abstract partial record CitadelEnemyState : LogicBlockState
{
    /// <summary>
    /// 出現待ち
    /// </summary>
    public record Idle : CitadelEnemyState, IGet<CitadelEnemyLogic.Input.Spawned>
    {
        public Type On(in CitadelEnemyLogic.Input.Spawned input) => To<Armored>();
    }

    /// <summary>
    /// 砲台に守られている
    /// </summary>
    public record Armored : CitadelEnemyState,
        IGet<CitadelEnemyLogic.Input.PartBroken>,
        IGet<CitadelEnemyLogic.Input.Removed>
    {
        public Armored()
        {
            this.OnEnter(() => Output(new CitadelEnemyLogic.Output.ArmorChanged(false, CitadelEnemyLogic.ARMORED_SCALE)));
        }

        public Type On(in CitadelEnemyLogic.Input.PartBroken input) => input.Left <= 0 ? To<Exposed>() : ToSelf();

        public Type On(in CitadelEnemyLogic.Input.Removed input) => To<Idle>();
    }

    /// <summary>
    /// 炉心がむき出し
    /// </summary>
    public record Exposed : CitadelEnemyState, IGet<CitadelEnemyLogic.Input.Removed>
    {
        public Exposed()
        {
            this.OnEnter(() => Output(new CitadelEnemyLogic.Output.ArmorChanged(true, 1f)));
        }

        public Type On(in CitadelEnemyLogic.Input.Removed input) => To<Idle>();
    }
}
