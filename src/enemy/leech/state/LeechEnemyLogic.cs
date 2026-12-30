namespace EternalJourney.Enemy.Leech.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Ship;

/// <summary>
/// 吸着型の攻撃ロジックインターフェース
/// </summary>
public interface ILeechEnemyLogic : ILogicBlock;

/// <summary>
/// 吸着型の攻撃ロジック。船体の縁に着いたら取り付き、倒されるまで HP と SP を奪い続ける
/// （取り付くまでの移動と、被弾は StandardEnemyLogic が受け持つ）
/// </summary>
[Meta]
public partial class LeechEnemyLogic : LogicBlock, ILeechEnemyLogic
{
    public LeechEnemyLogic()
    {
        // ステートを事前確保
        Set(new LeechEnemyState.Idle());
        Set(new LeechEnemyState.Flying());
        Set(new LeechEnemyState.Latched());
    }

    /// <summary>
    /// 船体の縁からこの距離まで近づいたら取り付く（px。機体の半径を除く）
    /// </summary>
    public const float LATCH_GAP = 4f;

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
        public readonly record struct PhysicsProcess(float Delta);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 取り付いた／離れた
        /// </summary>
        public readonly record struct LatchChanged(bool Latched);
    }
}

/// <summary>
/// 吸着型の攻撃の状態定義
/// </summary>
[StateDiagram]
public abstract partial record LeechEnemyState : LogicBlockState
{
    /// <summary>
    /// 出現待ち
    /// </summary>
    public record Idle : LeechEnemyState, IGet<LeechEnemyLogic.Input.Spawned>
    {
        public Type On(in LeechEnemyLogic.Input.Spawned input) => To<Flying>();
    }

    /// <summary>
    /// 船へ向かって飛んでいる
    /// </summary>
    public record Flying : LeechEnemyState, IGet<LeechEnemyLogic.Input.PhysicsProcess>, IGet<LeechEnemyLogic.Input.Removed>
    {
        public Type On(in LeechEnemyLogic.Input.PhysicsProcess input)
        {
            ILeechEnemy enemy = Get<ILeechEnemy>();
            float gap = Get<IShip>().Hull.Distance(enemy.GlobalPosition) - enemy.BodyRadius;
            return gap <= LeechEnemyLogic.LATCH_GAP ? To<Latched>() : ToSelf();
        }

        public Type On(in LeechEnemyLogic.Input.Removed input) => To<Idle>();
    }

    /// <summary>
    /// 船体に取り付いている
    /// </summary>
    public record Latched : LeechEnemyState, IGet<LeechEnemyLogic.Input.PhysicsProcess>, IGet<LeechEnemyLogic.Input.Removed>
    {
        public Latched()
        {
            this.OnEnter(() => Output(new LeechEnemyLogic.Output.LatchChanged(true)));
            this.OnExit(() => Output(new LeechEnemyLogic.Output.LatchChanged(false)));
        }

        public Type On(in LeechEnemyLogic.Input.PhysicsProcess input)
        {
            ILeechEnemy enemy = Get<ILeechEnemy>();
            // ハッキング中と、バリアに守られている間は奪えない
            IBattleRepo battleRepo = Get<IBattleRepo>();
            if (!enemy.IsHacked && !battleRepo.ShipBarrier.Value)
            {
                battleRepo.RequestShipDamage(enemy.BiteAtk * input.Delta);
                battleRepo.DrainEnergy(enemy.SpDrain * input.Delta);
            }
            return ToSelf();
        }

        public Type On(in LeechEnemyLogic.Input.Removed input) => To<Idle>();
    }
}
