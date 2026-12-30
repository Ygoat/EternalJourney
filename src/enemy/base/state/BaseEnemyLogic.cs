namespace EternalJourney.Enemy.Base.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.StatusEffect;
using EternalJourney.Common.Traits;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// エネミーロジックインターフェース
/// </summary>
public interface IBaseEnemyLogic : ILogicBlock;

/// <summary>
/// エネミーロジック
/// </summary>
[Meta]
public partial class BaseEnemyLogic : LogicBlock, IBaseEnemyLogic
{
    public BaseEnemyLogic()
    {
        // ステートを事前確保
        Set(new BaseEnemyState.DummyState());
    }


    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 弾以外のダメージ（レーザー・放射・毒・爆発・SP）
        /// </summary>
        public readonly record struct Damaged(float Damage, DamageKind Kind, WeaponType? Weapon = null);

        /// <summary>
        /// 毒が回った（一定の間隔ごと）
        /// </summary>
        public readonly record struct PoisonTicked;

        /// <summary>
        /// スタン開始
        /// </summary>
        public readonly record struct StunStart;

        /// <summary>
        /// スタン終了
        /// </summary>
        public readonly record struct StunEnd;

        /// <summary>
        /// ハッキングの有無が変わった
        /// </summary>
        public readonly record struct HackChanged(bool Active);

        /// <summary>
        /// 感電の有無が変わった
        /// </summary>
        public readonly record struct SparkChanged(bool Active);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 減少後耐久値
        /// </summary>
        public readonly record struct ReduceDurability(float ReducedDurability);

        /// <summary>
        /// スタン開始
        /// </summary>
        public readonly record struct StunStart;

        /// <summary>
        /// スタン終了
        /// </summary>
        public readonly record struct StunEnd;

        /// <summary>
        /// 武器の狙う相手を切り替える（ハッキング中はほかの敵）
        /// </summary>
        public readonly record struct Hacked(bool Active);

        /// <summary>
        /// 感電による減速を反映する
        /// </summary>
        /// <param name="Active">感電中か</param>
        /// <param name="MoveSpeedMultiplier">移動速度の倍率</param>
        /// <param name="FireIntervalMultiplier">射撃間隔の倍率</param>
        public readonly record struct Sparked(bool Active, float MoveSpeedMultiplier, float FireIntervalMultiplier);
    }

}

/// <summary>
/// 状態定義
/// </summary>
[StateDiagram]
public abstract partial record BaseEnemyState : LogicBlockState
{
    /// <summary>
    /// スポーン待機
    /// </summary>
    public record DummyState : BaseEnemyState, IGet<BaseEnemyLogic.Input.Damaged>, IGet<BaseEnemyLogic.Input.PoisonTicked>, IGet<BaseEnemyLogic.Input.StunStart>, IGet<BaseEnemyLogic.Input.StunEnd>,
        IGet<BaseEnemyLogic.Input.HackChanged>, IGet<BaseEnemyLogic.Input.SparkChanged>
    {
        public DummyState()
        {
        }

        public Type On(in BaseEnemyLogic.Input.Damaged input) => Hit(input.Damage, input.Kind, input.Weapon);

        public Type On(in BaseEnemyLogic.Input.PoisonTicked input) => Hit(Get<IBattleRepo>().PoisonDamage, DamageKind.Poison);

        private Type Hit(float damage, DamageKind kind, WeaponType? weapon = null)
        {
            Output(new BaseEnemyLogic.Output.ReduceDurability(Get<IBattleRepo>().HitEnemy(Get<IBaseEnemy>(), damage, kind, weapon)));
            return ToSelf();
        }

        public Type On(in BaseEnemyLogic.Input.StunStart input)
        {
            Output(new BaseEnemyLogic.Output.StunStart());
            return ToSelf();
        }

        public Type On(in BaseEnemyLogic.Input.StunEnd input)
        {
            Output(new BaseEnemyLogic.Output.StunEnd());
            return ToSelf();
        }

        public Type On(in BaseEnemyLogic.Input.HackChanged input)
        {
            Output(new BaseEnemyLogic.Output.Hacked(input.Active));
            return ToSelf();
        }

        public Type On(in BaseEnemyLogic.Input.SparkChanged input)
        {
            Output(input.Active
                ? new BaseEnemyLogic.Output.Sparked(true, SparkEffect.MOVE_SPEED_MULTIPLIER, SparkEffect.FIRE_INTERVAL_MULTIPLIER)
                : new BaseEnemyLogic.Output.Sparked(false, 1f, 1f));
            return ToSelf();
        }
    }
}
