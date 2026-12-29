namespace EternalJourney.BulletFactory.Standard.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;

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
        Set(new ShotCounter());
    }

    /// <summary>
    /// 撃った回数（全方位射撃の間隔を数える）
    /// </summary>
    public sealed class ShotCounter
    {
        public int Count { get; set; }
    }


    public static class Input
    {
        /// <summary>
        /// 発射リクエスト
        /// </summary>
        public readonly record struct FireRequested(bool CanOmniShot = false);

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
        public readonly record struct Fire(bool OmniShot);

        /// <summary>
        /// クールダウン開始
        /// </summary>
        public readonly record struct StartCoolDown;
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
            Output(new StandardBulletFactoryLogic.Output.Fire(input.CanOmniShot && CountOmniShot()));
            return To<CoolDown>();
        }

        /// <summary>
        /// 進化「全方位射撃」を得ていれば回数を数え、決まった回数ごとに true を返す
        /// </summary>
        private bool CountOmniShot()
        {
            if (!Get<IBattleRepo>().Research.Value.Has(Evolution.OmniShot))
            {
                return false;
            }
            StandardBulletFactoryLogic.ShotCounter counter = Get<StandardBulletFactoryLogic.ShotCounter>();
            counter.Count = (counter.Count + 1) % EvolutionCatalog.OMNI_SHOT_EVERY;
            return counter.Count == 0;
        }
    }

    /// <summary>
    /// クールダウン状態
    /// </summary>
    public record CoolDown : StandardBulletFactoryState, IGet<StandardBulletFactoryLogic.Input.CoolDownComplete>
    {
        public CoolDown()
        {
            this.OnEnter(() => Output(new StandardBulletFactoryLogic.Output.StartCoolDown()));
        }

        public Type On(in StandardBulletFactoryLogic.Input.CoolDownComplete input) => To<Ready>();
    }
}
