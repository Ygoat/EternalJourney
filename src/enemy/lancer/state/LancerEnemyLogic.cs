namespace EternalJourney.Enemy.Lancer.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Ship;
using Godot;

/// <summary>
/// 光線砲型の攻撃ロジックインターフェース
/// </summary>
public interface ILancerEnemyLogic : ILogicBlock;

/// <summary>
/// 光線砲型の攻撃ロジック。間合いに入ったら力を溜め、強力なレーザーを放ち、冷めるまで休む、を繰り返す
/// （移動・被弾は StandardEnemyLogic が受け持つ）
/// </summary>
[Meta]
public partial class LancerEnemyLogic : LogicBlock, ILancerEnemyLogic
{
    public LancerEnemyLogic()
    {
        // ステートを事前確保
        Set(new LancerEnemyState.Idle());
        Set(new LancerEnemyState.Approaching());
        Set(new LancerEnemyState.Charging());
        Set(new LancerEnemyState.Firing());
        Set(new LancerEnemyState.Cooling());
    }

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
        /// 溜めの進み具合（0〜1。0 で光を消す）
        /// </summary>
        public readonly record struct Charge(float Ratio);

        /// <summary>
        /// レーザーの照射の有無
        /// </summary>
        public readonly record struct Beam(bool Active);
    }
}

/// <summary>
/// 光線砲型の攻撃の状態定義
/// </summary>
[StateDiagram]
public abstract partial record LancerEnemyState : LogicBlockState
{
    /// <summary>
    /// 出現待ち
    /// </summary>
    public record Idle : LancerEnemyState, IGet<LancerEnemyLogic.Input.Spawned>
    {
        public Type On(in LancerEnemyLogic.Input.Spawned input) => To<Approaching>();
    }

    /// <summary>
    /// 出現している間
    /// </summary>
    public abstract record Active : LancerEnemyState, IGet<LancerEnemyLogic.Input.Removed>
    {
        /// <summary>
        /// この状態に入ってからの時間（秒。OnEnterで初期化する）
        /// </summary>
        protected float Elapsed { get; set; }

        public Type On(in LancerEnemyLogic.Input.Removed input) => To<Idle>();
    }

    /// <summary>
    /// 間合いに入るまで近づく
    /// </summary>
    public record Approaching : Active, IGet<LancerEnemyLogic.Input.PhysicsProcess>
    {
        public Type On(in LancerEnemyLogic.Input.PhysicsProcess input)
        {
            ILancerEnemy enemy = Get<ILancerEnemy>();
            return Get<IShip>().Hull.Distance(enemy.GlobalPosition) <= enemy.FireRange ? To<Charging>() : ToSelf();
        }
    }

    /// <summary>
    /// 力を溜める（落とすならこの間）
    /// </summary>
    public record Charging : Active, IGet<LancerEnemyLogic.Input.PhysicsProcess>
    {
        public Charging()
        {
            this.OnEnter(() => Elapsed = 0f);
            this.OnExit(() => Output(new LancerEnemyLogic.Output.Charge(0f)));
        }

        public Type On(in LancerEnemyLogic.Input.PhysicsProcess input)
        {
            float duration = Get<ILancerEnemy>().ChargeDuration;
            Elapsed += input.Delta;
            Output(new LancerEnemyLogic.Output.Charge(Mathf.Clamp(Elapsed / duration, 0.01f, 1f)));
            return Elapsed >= duration ? To<Firing>() : ToSelf();
        }
    }

    /// <summary>
    /// レーザーを放つ
    /// </summary>
    public record Firing : Active, IGet<LancerEnemyLogic.Input.PhysicsProcess>
    {
        public Firing()
        {
            this.OnEnter(() =>
            {
                Elapsed = 0f;
                Output(new LancerEnemyLogic.Output.Beam(true));
            });
            this.OnExit(() => Output(new LancerEnemyLogic.Output.Beam(false)));
        }

        public Type On(in LancerEnemyLogic.Input.PhysicsProcess input)
        {
            ILancerEnemy enemy = Get<ILancerEnemy>();
            // ハッキング中は船に当てない
            if (!enemy.IsHacked)
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                battleRepo.RequestShipDamage(enemy.BeamAtk * input.Delta);
                IShip ship = Get<IShip>();
                battleRepo.NotifyShieldStruck(ship.Hull.EntryPoint(enemy.GlobalPosition, ship.AimPointFrom(enemy.GlobalPosition)));
            }
            Elapsed += input.Delta;
            return Elapsed >= enemy.BeamDuration ? To<Cooling>() : ToSelf();
        }
    }

    /// <summary>
    /// 砲が冷めるのを待つ
    /// </summary>
    public record Cooling : Active, IGet<LancerEnemyLogic.Input.PhysicsProcess>
    {
        public Cooling()
        {
            this.OnEnter(() => Elapsed = 0f);
        }

        public Type On(in LancerEnemyLogic.Input.PhysicsProcess input)
        {
            Elapsed += input.Delta;
            return Elapsed >= Get<ILancerEnemy>().CoolDuration ? To<Charging>() : ToSelf();
        }
    }
}
