namespace EternalJourney.ResearchLab.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.Battle.Domain;

/// <summary>
/// 研究室ロジックインターフェース
/// </summary>
public interface IResearchLabLogic : ILogicBlock;

/// <summary>
/// 研究室ロジック
/// スクラップと研究コストを監視して研究可否を表示に伝え、タップされたら研究を開始する
/// </summary>
[Meta]
public partial class ResearchLabLogic : LogicBlock, IResearchLabLogic
{
    public ResearchLabLogic()
    {
        // ステートを事前確保
        Set(new ResearchLabState.Watching());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 研究室がタップされた
        /// </summary>
        public readonly record struct Pressed;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 研究可否・コストの変化
        /// </summary>
        /// <param name="CanResearch">スクラップが足りているか</param>
        /// <param name="CostText">研究室に表示するコスト文字列</param>
        /// <param name="Charge">必要なスクラップの溜まり具合（0〜1）</param>
        public readonly record struct AvailabilityChanged(bool CanResearch, string CostText, float Charge);

        /// <summary>
        /// 必要なスクラップが溜まった瞬間（知らせの演出用）
        /// </summary>
        public readonly record struct Charged;
    }
}

/// <summary>
/// 研究室状態定義
/// </summary>
[StateDiagram]
public abstract partial record ResearchLabState : LogicBlockState
{
    /// <summary>
    /// 監視中（スクラップ・コストの変化を表示に伝える）
    /// </summary>
    public record Watching : ResearchLabState, IGet<ResearchLabLogic.Input.Pressed>
    {
        private AutoValue<int>.Binding? _scrapBinding;
        private AutoValue<int>.Binding? _costBinding;
        private AutoValue<bool>.Binding? _autoBinding;

        /// <summary>
        /// 最新のスクラップ数（OnEnterで初期化する）
        /// </summary>
        private int _scrap;

        /// <summary>
        /// 最新の研究コスト（OnEnterで初期化する）
        /// </summary>
        private int _cost;

        /// <summary>
        /// 直前に研究できる状態だったか（溜まった瞬間を見つける。OnEnterで初期化する）
        /// </summary>
        private bool _wasReady;

        public Watching()
        {
            this.OnEnter(() =>
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                _scrap = battleRepo.Scrap.Value;
                _cost = battleRepo.ResearchCost.Value;
                _wasReady = false;
                // 購読登録時に現在値が即時通知される
                _scrapBinding = battleRepo.Scrap.Bind();
                _scrapBinding.OnValue(v => { _scrap = v; Notify(); });
                _costBinding = battleRepo.ResearchCost.Bind();
                _costBinding.OnValue(v => { _cost = v; Notify(); });
                _autoBinding = battleRepo.AutoMode.Bind();
                _autoBinding.OnValue(_ => Notify());
                battleRepo.ResearchFinished += Notify;
            });
            this.OnExit(() =>
            {
                _scrapBinding?.Dispose();
                _scrapBinding = null;
                _costBinding?.Dispose();
                _costBinding = null;
                _autoBinding?.Dispose();
                _autoBinding = null;
                Get<IBattleRepo>().ResearchFinished -= Notify;
            });
        }

        private void Notify()
        {
            bool canResearch = _scrap >= _cost;
            Output(new ResearchLabLogic.Output.AvailabilityChanged(
                canResearch, $"LAB {_cost}", Math.Clamp((float)_scrap / _cost, 0f, 1f)));
            if (canResearch && !_wasReady)
            {
                Output(new ResearchLabLogic.Output.Charged());
            }
            _wasReady = canResearch;
            // Auto モードでは、スクラップが足りたらすぐに研究を始める
            if (canResearch && Get<IBattleRepo>().AutoMode.Value)
            {
                Get<IBattleRepo>().TryStartResearch();
            }
        }

        public Type On(in ResearchLabLogic.Input.Pressed input)
        {
            // 可否の最終判定は Repo が行う（不足なら何も起きない）
            Get<IBattleRepo>().TryStartResearch();
            return ToSelf();
        }
    }
}
