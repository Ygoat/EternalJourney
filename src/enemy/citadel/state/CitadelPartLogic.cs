namespace EternalJourney.Enemy.Citadel.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Bullet.Base;
using EternalJourney.Cores.Models.Enemy;

/// <summary>
/// 砲台のロジックインターフェース
/// </summary>
public interface ICitadelPartLogic : ILogicBlock;

/// <summary>
/// 部位破壊型ボスの砲台のロジック（被弾と破壊）。壊れても取り除かず、残骸として本体に残す
/// </summary>
[Meta]
public partial class CitadelPartLogic : LogicBlock, ICitadelPartLogic
{
    public CitadelPartLogic()
    {
        // ステートを事前確保
        Set(new CitadelPartState.Intact());
        Set(new CitadelPartState.Broken());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 被弾
        /// </summary>
        public readonly record struct BulletHit(IBaseBullet BaseBullet);

        /// <summary>
        /// 物理フレーム（弾以外で減った耐久もここで拾う）
        /// </summary>
        public readonly record struct PhysicsProcess;

        /// <summary>
        /// 元どおりに直す（ボスの出現時）
        /// </summary>
        public readonly record struct Restored;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 耐久の変化
        /// </summary>
        public readonly record struct CurrentDurChange(float CurrentDur);

        /// <summary>
        /// 損傷段階
        /// </summary>
        public readonly record struct DamageStageChanged(EnemyDamageStage Stage);

        /// <summary>
        /// 壊れているかの変化
        /// </summary>
        public readonly record struct BrokenChanged(bool Broken);
    }
}

/// <summary>
/// 砲台の状態定義
/// </summary>
[StateDiagram]
public abstract partial record CitadelPartState : LogicBlockState
{
    /// <summary>
    /// 動いている
    /// </summary>
    public record Intact : CitadelPartState,
        IGet<CitadelPartLogic.Input.BulletHit>,
        IGet<CitadelPartLogic.Input.PhysicsProcess>
    {
        public Intact()
        {
            this.OnEnter(() => Output(new CitadelPartLogic.Output.BrokenChanged(false)));
        }

        public Type On(in CitadelPartLogic.Input.BulletHit input)
        {
            ICitadelPart part = Get<ICitadelPart>();
            float currentDur = Get<IBattleRepo>().ReduceEnemyDurability(
                part.Status.CurrentDur,
                input.BaseBullet.Status.Atk * input.BaseBullet.DamageMultiplier,
                input.BaseBullet.Status.Def,
                part.Status.Def);
            Output(new CitadelPartLogic.Output.CurrentDurChange(currentDur));
            return Check(part);
        }

        public Type On(in CitadelPartLogic.Input.PhysicsProcess input) => Check(Get<ICitadelPart>());

        private Type Check(ICitadelPart part)
        {
            Output(new CitadelPartLogic.Output.DamageStageChanged(EnemyDamage.StageOf(part.Status.CurrentDur, part.Status.MaxDur)));
            if (part.Status.CurrentDur > 0f)
            {
                return ToSelf();
            }
            IBattleRepo battleRepo = Get<IBattleRepo>();
            battleRepo.ScoreCountUp(part.ScoreValue);
            battleRepo.OnEnemyDestroyed(part);
            return To<Broken>();
        }
    }

    /// <summary>
    /// 壊れた（ボスが出直すまでこのまま）
    /// </summary>
    public record Broken : CitadelPartState, IGet<CitadelPartLogic.Input.Restored>
    {
        public Broken()
        {
            this.OnEnter(() => Output(new CitadelPartLogic.Output.BrokenChanged(true)));
        }

        public Type On(in CitadelPartLogic.Input.Restored input) => To<Intact>();
    }
}
