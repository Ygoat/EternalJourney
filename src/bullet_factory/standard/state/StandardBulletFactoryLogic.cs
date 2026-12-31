namespace EternalJourney.BulletFactory.Standard.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.StatusEffect.Domain;

/// <summary>
/// スタンダード弾丸ファクトリロジックインターフェース
/// </summary>
public interface IStandardBulletFactoryLogic : ILogicBlock;

/// <summary>
/// スタンダード弾丸ファクトリロジック
/// Ready → CoolDown → Ready のサイクルで弾丸射出とクールダウンを管理
/// </summary>
[Meta]
public partial class StandardBulletFactoryLogic : LogicBlock, IStandardBulletFactoryLogic
{
    public StandardBulletFactoryLogic()
    {
        // ステートを事前確保
        Set(new StandardBulletFactoryState.Ready());
        Set(new StandardBulletFactoryState.CoolDown());
    }

    public static class Input
    {
        /// <summary>
        /// 発射リクエスト
        /// </summary>
        /// <param name="Owner">撃つ敵の状態異常の持ち主（船の武器は null）</param>
        public readonly record struct FireRequested(IStatusTarget? Owner = null);

        /// <summary>
        /// クールダウン完了
        /// </summary>
        public readonly record struct CoolDownComplete;
    }

    public static class Output
    {
        /// <summary>
        /// 発射
        /// </summary>
        /// <param name="Shot">状態異常を受けた敵の射撃（船の武器は null）</param>
        public readonly record struct Fire(StatusShot? Shot);

        /// <summary>
        /// クールダウン開始
        /// </summary>
        /// <param name="IntervalScale">状態異常（感電）による発射間隔の倍率</param>
        public readonly record struct StartCoolDown(float IntervalScale);
    }

}

[StateDiagram]
public abstract partial record StandardBulletFactoryState : LogicBlockState
{
    /// <summary>
    /// 発射可能状態
    /// </summary>
    public record Ready : StandardBulletFactoryState, IGet<StandardBulletFactoryLogic.Input.FireRequested>
    {
        public Type On(in StandardBulletFactoryLogic.Input.FireRequested input)
        {
            StatusField status = Get<IBattleRepo>().Status;
            StatusShot? shot = input.Owner is IStatusTarget owner ? status.PlanShot(owner) : null;
            // 停止しているか、混乱して狙う相手がいない間は撃たない（待ち時間も始めず、撃てるようになったらすぐ撃つ）
            if (shot is { CanShoot: false })
            {
                return ToSelf();
            }
            Output(new StandardBulletFactoryLogic.Output.Fire(shot));
            CoolDown coolDown = Get<CoolDown>();
            coolDown.IntervalScale = 1f;
            if (input.Owner is IStatusTarget shooter)
            {
                coolDown.IntervalScale = status.Of(shooter)?.FireIntervalScale ?? 1f;
                status.BurnOnShot(shooter);
            }
            return To<CoolDown>();
        }
    }

    /// <summary>
    /// クールダウン状態
    /// </summary>
    public record CoolDown : StandardBulletFactoryState, IGet<StandardBulletFactoryLogic.Input.CoolDownComplete>
    {
        /// <summary>
        /// 発射間隔の倍率（遷移する前に設定する）
        /// </summary>
        public float IntervalScale { get; set; } = 1f;

        public CoolDown()
        {
            this.OnEnter(() => Output(new StandardBulletFactoryLogic.Output.StartCoolDown(IntervalScale)));
        }

        public Type On(in StandardBulletFactoryLogic.Input.CoolDownComplete input) => To<Ready>();
    }
}
