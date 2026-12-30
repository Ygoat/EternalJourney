namespace EternalJourney.Enemy.Guardian.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

/// <summary>
/// 盾持ち型の構えのロジックインターフェース
/// </summary>
public interface IGuardianEnemyLogic : ILogicBlock;

/// <summary>
/// 盾持ち型の構えのロジック。盾を張っている間は船の狙いを引きつけ、受けるダメージを減らす。
/// 耐久が半分を切ると盾が割れ、狙いも引きつけなくなる（移動・被弾は StandardEnemyLogic が受け持つ）
/// </summary>
[Meta]
public partial class GuardianEnemyLogic : LogicBlock, IGuardianEnemyLogic
{
    public GuardianEnemyLogic()
    {
        // ステートを事前確保
        Set(new GuardianEnemyState.Idle());
        Set(new GuardianEnemyState.Guarding());
        Set(new GuardianEnemyState.Broken());
    }

    /// <summary>
    /// 盾が割れる耐久の割合
    /// </summary>
    public const float BREAK_RATIO = 0.5f;

    /// <summary>
    /// 盾を張っている間のダメージの倍率
    /// </summary>
    public const float GUARD_DAMAGE = 0.4f;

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
        /// <param name="HpRatio">残り耐久の割合</param>
        public readonly record struct PhysicsProcess(float HpRatio);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 構えが変わった
        /// </summary>
        /// <param name="Guarding">盾を張っているか</param>
        /// <param name="DamageTakenScale">受けるダメージの倍率</param>
        public readonly record struct StanceChanged(bool Guarding, float DamageTakenScale);

        /// <summary>
        /// 盾が割れた
        /// </summary>
        public readonly record struct Shattered;
    }
}

/// <summary>
/// 盾持ち型の構えの状態定義
/// </summary>
[StateDiagram]
public abstract partial record GuardianEnemyState : LogicBlockState
{
    /// <summary>
    /// 出現待ち
    /// </summary>
    public record Idle : GuardianEnemyState, IGet<GuardianEnemyLogic.Input.Spawned>
    {
        public Idle()
        {
            this.OnEnter(() => Output(new GuardianEnemyLogic.Output.StanceChanged(false, 1f)));
        }

        public Type On(in GuardianEnemyLogic.Input.Spawned input) => To<Guarding>();
    }

    /// <summary>
    /// 盾を張っている
    /// </summary>
    public record Guarding : GuardianEnemyState,
        IGet<GuardianEnemyLogic.Input.PhysicsProcess>, IGet<GuardianEnemyLogic.Input.Removed>
    {
        public Guarding()
        {
            this.OnEnter(() => Output(new GuardianEnemyLogic.Output.StanceChanged(true, GuardianEnemyLogic.GUARD_DAMAGE)));
        }

        public Type On(in GuardianEnemyLogic.Input.PhysicsProcess input)
        {
            if (input.HpRatio >= GuardianEnemyLogic.BREAK_RATIO)
            {
                return ToSelf();
            }
            Output(new GuardianEnemyLogic.Output.Shattered());
            return To<Broken>();
        }

        public Type On(in GuardianEnemyLogic.Input.Removed input) => To<Idle>();
    }

    /// <summary>
    /// 盾が割れた
    /// </summary>
    public record Broken : GuardianEnemyState, IGet<GuardianEnemyLogic.Input.Removed>
    {
        public Broken()
        {
            this.OnEnter(() => Output(new GuardianEnemyLogic.Output.StanceChanged(false, 1f)));
        }

        public Type On(in GuardianEnemyLogic.Input.Removed input) => To<Idle>();
    }
}
