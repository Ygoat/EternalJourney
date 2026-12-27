namespace EternalJourney.BattleOpening.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;

/// <summary>
/// バトルの始まりの演出ロジックインターフェース
/// </summary>
public interface IBattleOpeningLogic : ILogicBlock;

/// <summary>
/// バトルの始まりの進行（船の到着 → 文字を表示 → 静かな間 → 交戦開始）
/// </summary>
[Meta]
public partial class BattleOpeningLogic : LogicBlock, IBattleOpeningLogic
{
    public BattleOpeningLogic()
    {
        // ステートを事前確保
        Set(new BattleOpeningState.WaitingShip());
        Set(new BattleOpeningState.ShowingTitle());
        Set(new BattleOpeningState.Lull());
        Set(new BattleOpeningState.Finished());
    }

    /// <summary>
    /// 表示する文字
    /// </summary>
    public const string TITLE = "Start A Journey";

    /// <summary>
    /// 文字を表示する時間（秒）
    /// </summary>
    public const float TITLE_DURATION = 1.5f;

    /// <summary>
    /// 文字が消えてから敵が出るまでの時間（秒）
    /// </summary>
    public const float LULL_DURATION = 3f;

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 船が中央に着いた
        /// </summary>
        public readonly record struct ShipArrived;

        /// <summary>
        /// 時間が進んだ
        /// </summary>
        public readonly record struct Process(float Delta);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 文字を Duration 秒だけ表示する
        /// </summary>
        public readonly record struct TitleShown(string Text, float Duration);
    }
}

/// <summary>
/// バトルの始まりの演出の状態定義
/// </summary>
[StateDiagram]
public abstract partial record BattleOpeningState : LogicBlockState
{
    /// <summary>
    /// 船が中央に着くのを待つ
    /// </summary>
    public record WaitingShip : BattleOpeningState, IGet<BattleOpeningLogic.Input.ShipArrived>
    {
        public WaitingShip()
        {
            this.OnEnter(() => Get<IBattleRepo>().ShipArrived += OnShipArrived);
            this.OnExit(() => Get<IBattleRepo>().ShipArrived -= OnShipArrived);
        }

        private void OnShipArrived() => Input(new BattleOpeningLogic.Input.ShipArrived());

        public Type On(in BattleOpeningLogic.Input.ShipArrived input) => To<ShowingTitle>();
    }

    /// <summary>
    /// 文字を表示している
    /// </summary>
    public record ShowingTitle : BattleOpeningState, IGet<BattleOpeningLogic.Input.Process>
    {
        private float _elapsed;

        public ShowingTitle()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                Output(new BattleOpeningLogic.Output.TitleShown(BattleOpeningLogic.TITLE, BattleOpeningLogic.TITLE_DURATION));
            });
        }

        public Type On(in BattleOpeningLogic.Input.Process input)
        {
            _elapsed += input.Delta;
            return _elapsed >= BattleOpeningLogic.TITLE_DURATION ? To<Lull>() : ToSelf();
        }
    }

    /// <summary>
    /// 敵が出るまでの静かな間
    /// </summary>
    public record Lull : BattleOpeningState, IGet<BattleOpeningLogic.Input.Process>
    {
        private float _elapsed;

        public Lull()
        {
            this.OnEnter(() => _elapsed = 0f);
        }

        public Type On(in BattleOpeningLogic.Input.Process input)
        {
            _elapsed += input.Delta;
            return _elapsed >= BattleOpeningLogic.LULL_DURATION ? To<Finished>() : ToSelf();
        }
    }

    /// <summary>
    /// 演出が終わり、敵との交戦が始まった
    /// </summary>
    public record Finished : BattleOpeningState
    {
        public Finished()
        {
            this.OnEnter(() => Get<IBattleRepo>().StartEngagement());
        }
    }
}
