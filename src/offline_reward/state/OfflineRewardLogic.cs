namespace EternalJourney.OfflineReward.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;

/// <summary>
/// 留守中の報酬ロジックインターフェース
/// </summary>
public interface IOfflineRewardLogic : ILogicBlock;

/// <summary>
/// 留守中の報酬ロジック。タイトルに着いたとき、受け取っていない報酬があれば知らせる
/// </summary>
[Meta]
public partial class OfflineRewardLogic : LogicBlock, IOfflineRewardLogic
{
    public OfflineRewardLogic()
    {
        // ステートを事前確保
        Set(new OfflineRewardState.Hidden());
        Set(new OfflineRewardState.Offering());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// タイトルに着いた
        /// </summary>
        public readonly record struct MenuEntered;

        /// <summary>
        /// 受け取るボタンを押した
        /// </summary>
        public readonly record struct ClaimPressed;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 報酬を知らせる
        /// </summary>
        /// <param name="AwayText">留守にしていた時間</param>
        /// <param name="CoresText">もらえるコア</param>
        public readonly record struct Offered(string AwayText, string CoresText);

        /// <summary>
        /// 画面を閉じる
        /// </summary>
        public readonly record struct Closed;
    }
}

/// <summary>
/// 留守中の報酬の状態定義
/// </summary>
[StateDiagram]
public abstract partial record OfflineRewardState : LogicBlockState
{
    /// <summary>
    /// 出していない
    /// </summary>
    public record Hidden : OfflineRewardState, IGet<OfflineRewardLogic.Input.MenuEntered>
    {
        public Hidden()
        {
            this.OnEnter(() => Get<IAppRepo>().MainMenuEntered += OnMainMenuEntered);
            this.OnEnter(() => Output(new OfflineRewardLogic.Output.Closed()));
            this.OnExit(() => Get<IAppRepo>().MainMenuEntered -= OnMainMenuEntered);
        }

        private void OnMainMenuEntered() => Input(new OfflineRewardLogic.Input.MenuEntered());

        public Type On(in OfflineRewardLogic.Input.MenuEntered input) =>
            Get<IProgressRepo>().PendingOffline is null ? ToSelf() : To<Offering>();
    }

    /// <summary>
    /// 受け取りを待つ
    /// </summary>
    public record Offering : OfflineRewardState, IGet<OfflineRewardLogic.Input.ClaimPressed>
    {
        public Offering()
        {
            this.OnEnter(() =>
            {
                if (Get<IProgressRepo>().PendingOffline is OfflineReward reward)
                {
                    Output(new OfflineRewardLogic.Output.Offered(
                        $"{ProgressText.Away(reward.Away)}ぶんの巡航で集めたコア", $"+{ProgressText.Cores(reward.Cores)}"));
                }
            });
        }

        public Type On(in OfflineRewardLogic.Input.ClaimPressed input)
        {
            Get<IProgressRepo>().ClaimOffline();
            return To<Hidden>();
        }
    }
}
