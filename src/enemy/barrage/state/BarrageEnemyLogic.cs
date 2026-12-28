namespace EternalJourney.Enemy.Barrage.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Godot;

/// <summary>
/// 弾幕型ボスの攻撃ロジックインターフェース
/// </summary>
public interface IBarrageEnemyLogic : ILogicBlock;

/// <summary>
/// 弾幕型ボスの攻撃ロジック。輪状の弾を回しながら撃つ時間と、撃たずに溜める時間を繰り返す。
/// 耐久が半分を切ると、逆向きに回る輪が1つ増える（移動・被弾は StandardEnemyLogic が受け持つ）
/// </summary>
[Meta]
public partial class BarrageEnemyLogic : LogicBlock, IBarrageEnemyLogic
{
    public BarrageEnemyLogic()
    {
        // ステートを事前確保
        Set(new BarrageEnemyState.Idle());
        Set(new BarrageEnemyState.Charging());
        Set(new BarrageEnemyState.Firing());
    }

    /// <summary>
    /// 輪が2つになる耐久の割合
    /// </summary>
    public const float ENRAGE_RATIO = 0.5f;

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
        /// <param name="HpRatio">残り耐久の割合</param>
        public readonly record struct PhysicsProcess(float Delta, float HpRatio);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 撃つ輪の数（0 なら撃たない）
        /// </summary>
        public readonly record struct RingsChanged(int Count);

        /// <summary>
        /// 砲口を回す角度（ラジアン。2つ目の輪は逆向きに回す）
        /// </summary>
        public readonly record struct Spin(float Angle);

        /// <summary>
        /// 溜めの進み具合（0〜1）
        /// </summary>
        public readonly record struct Charge(float Ratio);
    }
}

/// <summary>
/// 弾幕型ボスの攻撃の状態定義
/// </summary>
[StateDiagram]
public abstract partial record BarrageEnemyState : LogicBlockState
{
    /// <summary>
    /// 出現待ち
    /// </summary>
    public record Idle : BarrageEnemyState, IGet<BarrageEnemyLogic.Input.Spawned>
    {
        public Idle()
        {
            this.OnEnter(() => Output(new BarrageEnemyLogic.Output.RingsChanged(0)));
        }

        public Type On(in BarrageEnemyLogic.Input.Spawned input) => To<Charging>();
    }

    /// <summary>
    /// 出現している間
    /// </summary>
    public abstract record Active : BarrageEnemyState, IGet<BarrageEnemyLogic.Input.Removed>
    {
        /// <summary>
        /// この状態に入ってからの時間（秒。OnEnterで初期化する）
        /// </summary>
        protected float Elapsed { get; set; }

        public Type On(in BarrageEnemyLogic.Input.Removed input) => To<Idle>();
    }

    /// <summary>
    /// 溜め（撃たない。攻め込める間）
    /// </summary>
    public record Charging : Active, IGet<BarrageEnemyLogic.Input.PhysicsProcess>
    {
        public Charging()
        {
            this.OnEnter(() =>
            {
                Elapsed = 0f;
                Output(new BarrageEnemyLogic.Output.RingsChanged(0));
            });
            this.OnExit(() => Output(new BarrageEnemyLogic.Output.Charge(0f)));
        }

        public Type On(in BarrageEnemyLogic.Input.PhysicsProcess input)
        {
            float duration = Get<IBarrageEnemy>().ChargeDuration;
            Elapsed += input.Delta;
            Output(new BarrageEnemyLogic.Output.Charge(Math.Clamp(Elapsed / duration, 0f, 1f)));
            return Elapsed >= duration ? To<Firing>() : ToSelf();
        }
    }

    /// <summary>
    /// 輪状の弾を回しながら撃つ
    /// </summary>
    public record Firing : Active, IGet<BarrageEnemyLogic.Input.PhysicsProcess>
    {
        /// <summary>
        /// 今の輪の数（OnEnterで初期化する）
        /// </summary>
        private int _rings;

        public Firing()
        {
            this.OnEnter(() =>
            {
                Elapsed = 0f;
                _rings = 0;
            });
        }

        public Type On(in BarrageEnemyLogic.Input.PhysicsProcess input)
        {
            IBarrageEnemy enemy = Get<IBarrageEnemy>();
            Elapsed += input.Delta;
            if (Elapsed >= enemy.FireDuration)
            {
                return To<Charging>();
            }
            int rings = input.HpRatio < BarrageEnemyLogic.ENRAGE_RATIO ? 2 : 1;
            if (rings != _rings)
            {
                _rings = rings;
                Output(new BarrageEnemyLogic.Output.RingsChanged(rings));
            }
            Output(new BarrageEnemyLogic.Output.Spin(Mathf.DegToRad(enemy.SpinSpeed) * input.Delta));
            return ToSelf();
        }
    }
}
