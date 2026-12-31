namespace EternalJourney.EnemyArm.Base.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using Godot;

/// <summary>
/// 敵の兵装ロジックインターフェース
/// </summary>
public interface IEnemyArmLogic : ILogicBlock;

/// <summary>
/// 敵の兵装のロジック。出現後しばらく待ってから、溜める → 照射する → 冷ます、を繰り返す
/// </summary>
[Meta]
public partial class EnemyArmLogic : LogicBlock, IEnemyArmLogic
{
    public EnemyArmLogic()
    {
        // ステートを事前確保
        Set(new EnemyArmState.Idle());
        Set(new EnemyArmState.Arming());
        Set(new EnemyArmState.Charging());
        Set(new EnemyArmState.Firing());
        Set(new EnemyArmState.Cooling());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 持ち主が出現した
        /// </summary>
        public readonly record struct Spawned;

        /// <summary>
        /// 持ち主がいなくなった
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
        /// 照射の有無
        /// </summary>
        public readonly record struct Firing(bool Active);

        /// <summary>
        /// 照射の進み具合（0〜1）
        /// </summary>
        public readonly record struct Progress(float Ratio);
    }
}

/// <summary>
/// 敵の兵装の状態定義
/// </summary>
[StateDiagram]
public abstract partial record EnemyArmState : LogicBlockState
{
    /// <summary>
    /// 出現待ち
    /// </summary>
    public record Idle : EnemyArmState, IGet<EnemyArmLogic.Input.Spawned>
    {
        public Type On(in EnemyArmLogic.Input.Spawned input) => To<Arming>();
    }

    /// <summary>
    /// 持ち主がいる間
    /// </summary>
    public abstract record Active : EnemyArmState, IGet<EnemyArmLogic.Input.Removed>
    {
        /// <summary>
        /// この状態に入ってからの時間（秒）。
        /// 基底の OnEnter は派生どうしの遷移では呼ばれないので、派生ごとに OnEnter で初期化する
        /// </summary>
        protected float Elapsed { get; set; }

        public Type On(in EnemyArmLogic.Input.Removed input) => To<Idle>();
    }

    /// <summary>
    /// 出現してすぐは撃たない
    /// </summary>
    public record Arming : Active, IGet<EnemyArmLogic.Input.PhysicsProcess>
    {
        public Arming()
        {
            this.OnEnter(() => Elapsed = 0f);
        }

        public Type On(in EnemyArmLogic.Input.PhysicsProcess input)
        {
            Elapsed += input.Delta;
            return Elapsed >= Get<IEnemyArm>().FirstDelay ? To<Charging>() : ToSelf();
        }
    }

    /// <summary>
    /// 溜める（照射の前触れ）
    /// </summary>
    public record Charging : Active, IGet<EnemyArmLogic.Input.PhysicsProcess>
    {
        public Charging()
        {
            this.OnEnter(() => Elapsed = 0f);
            this.OnExit(() => Output(new EnemyArmLogic.Output.Charge(0f)));
        }

        public Type On(in EnemyArmLogic.Input.PhysicsProcess input)
        {
            float duration = Get<IEnemyArm>().ChargeDuration;
            Elapsed += input.Delta;
            Output(new EnemyArmLogic.Output.Charge(Mathf.Clamp(Elapsed / duration, 0.01f, 1f)));
            return Elapsed >= duration ? To<Firing>() : ToSelf();
        }
    }

    /// <summary>
    /// 照射する（船体に当たっている間だけ傷つける）
    /// </summary>
    public record Firing : Active, IGet<EnemyArmLogic.Input.PhysicsProcess>
    {
        /// <summary>
        /// 当たっている所のシールドを光らせる間隔（秒。毎フレームだと白く飛ぶ）
        /// </summary>
        private const float STRIKE_INTERVAL = 0.12f;

        /// <summary>
        /// 次にシールドを光らせるまでの時間（秒。OnEnterで初期化する）
        /// </summary>
        private float _nextStrike;

        public Firing()
        {
            this.OnEnter(() =>
            {
                Elapsed = 0f;
                _nextStrike = 0f;
            });
            this.OnEnter(() => Output(new EnemyArmLogic.Output.Firing(true)));
            this.OnExit(() => Output(new EnemyArmLogic.Output.Firing(false)));
            this.OnExit(() => Output(new EnemyArmLogic.Output.Progress(0f)));
        }

        public Type On(in EnemyArmLogic.Input.PhysicsProcess input)
        {
            IEnemyArm arm = Get<IEnemyArm>();
            Elapsed += input.Delta;
            Output(new EnemyArmLogic.Output.Progress(Mathf.Clamp(Elapsed / arm.FireDuration, 0f, 1f)));
            // 混乱中は船に当てない
            if (!arm.IsHarmless && arm.StruckPoint() is Vector2 point)
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                battleRepo.RequestShipDamage(arm.Atk * input.Delta);
                _nextStrike -= input.Delta;
                if (_nextStrike <= 0f)
                {
                    _nextStrike = STRIKE_INTERVAL;
                    battleRepo.NotifyShieldStruck(point);
                }
            }
            return Elapsed >= arm.FireDuration ? To<Cooling>() : ToSelf();
        }
    }

    /// <summary>
    /// 冷めるのを待つ
    /// </summary>
    public record Cooling : Active, IGet<EnemyArmLogic.Input.PhysicsProcess>
    {
        public Cooling()
        {
            this.OnEnter(() => Elapsed = 0f);
        }

        public Type On(in EnemyArmLogic.Input.PhysicsProcess input)
        {
            Elapsed += input.Delta;
            return Elapsed >= Get<IEnemyArm>().CoolDuration ? To<Charging>() : ToSelf();
        }
    }
}
