namespace EternalJourney.BattleMenu.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// バトルメニューロジックインターフェース
/// </summary>
public interface IBattleMenuLogic : ILogicBlock;

/// <summary>
/// バトルメニューロジック（一時停止・タイトルへ戻る・リザルトへ進む・音量調整）
/// </summary>
[Meta]
public partial class BattleMenuLogic : LogicBlock, IBattleMenuLogic
{
    public BattleMenuLogic()
    {
        // ステートを事前確保
        Set(new BattleMenuState.Waiting());
        Set(new BattleMenuState.Closed());
        Set(new BattleMenuState.Open());
        Set(new BattleMenuState.Unavailable());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// メニューボタン押下
        /// </summary>
        public readonly record struct MenuPressed;

        /// <summary>
        /// 再開ボタン押下
        /// </summary>
        public readonly record struct ResumePressed;

        /// <summary>
        /// タイトルへ戻るボタン押下
        /// </summary>
        public readonly record struct TitlePressed;

        /// <summary>
        /// リザルトへ進むボタン押下
        /// </summary>
        public readonly record struct ResultPressed;

        /// <summary>
        /// バトル開始
        /// </summary>
        public readonly record struct BattleStarted;

        /// <summary>
        /// ゲームオーバー
        /// </summary>
        public readonly record struct GameOver;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// メニューを開いた
        /// </summary>
        public readonly record struct Opened;

        /// <summary>
        /// メニューを閉じた
        /// </summary>
        public readonly record struct Closed;

        /// <summary>
        /// メニューを隠す（バトル開始前・ゲームオーバー後・画面遷移中）
        /// </summary>
        public readonly record struct Hidden;
    }
}

/// <summary>
/// バトルメニュー状態定義
/// </summary>
[StateDiagram]
public abstract partial record BattleMenuState : LogicBlockState
{
    /// <summary>
    /// バトル開始待ち
    /// </summary>
    public record Waiting : BattleMenuState, IGet<BattleMenuLogic.Input.BattleStarted>
    {
        public Waiting()
        {
            this.OnEnter(() =>
            {
                Get<IBattleRepo>().BattleStarted += OnBattleStarted;
                Output(new BattleMenuLogic.Output.Hidden());
            });
            this.OnExit(() => Get<IBattleRepo>().BattleStarted -= OnBattleStarted);
        }

        private void OnBattleStarted() => Input(new BattleMenuLogic.Input.BattleStarted());

        public Type On(in BattleMenuLogic.Input.BattleStarted input) => To<Closed>();
    }

    /// <summary>
    /// 閉じている（バトルUIのメニューボタンからの要求を待つ）
    /// </summary>
    public record Closed : BattleMenuState,
        IGet<BattleMenuLogic.Input.MenuPressed>,
        IGet<BattleMenuLogic.Input.GameOver>
    {
        /// <summary>
        /// 撃墜の購読用バインディング
        /// </summary>
        private AutoValue<bool>.Binding? _sunkBinding;

        public Closed()
        {
            this.OnEnter(() =>
            {
                Get<IBattleRepo>().GameOverOccurred += OnGameOver;
                Get<IBattleRepo>().MenuRequested += OnMenuRequested;
                _sunkBinding = Get<IBattleRepo>().ShipSunk.Bind();
                _sunkBinding.OnValue(OnSunkChanged);
                Output(new BattleMenuLogic.Output.Closed());
            });
            this.OnExit(() =>
            {
                _sunkBinding?.Dispose();
                _sunkBinding = null;
                Get<IBattleRepo>().MenuRequested -= OnMenuRequested;
                Get<IBattleRepo>().GameOverOccurred -= OnGameOver;
            });
        }

        private void OnGameOver() => Input(new BattleMenuLogic.Input.GameOver());

        /// <summary>
        /// 撃墜されて沈んでいく間は、もうメニューを開けない
        /// </summary>
        private void OnSunkChanged(bool sunk)
        {
            if (sunk)
            {
                Input(new BattleMenuLogic.Input.GameOver());
            }
        }

        private void OnMenuRequested() => Input(new BattleMenuLogic.Input.MenuPressed());

        public Type On(in BattleMenuLogic.Input.MenuPressed input)
        {
            Get<IBattleRepo>().SetPaused(PauseReason.Menu, true);
            return To<Open>();
        }

        public Type On(in BattleMenuLogic.Input.GameOver input) => To<Unavailable>();
    }

    /// <summary>
    /// 開いている（バトルは一時停止）
    /// </summary>
    public record Open : BattleMenuState,
        IGet<BattleMenuLogic.Input.ResumePressed>,
        IGet<BattleMenuLogic.Input.TitlePressed>,
        IGet<BattleMenuLogic.Input.ResultPressed>
    {
        public Open()
        {
            this.OnEnter(() => Output(new BattleMenuLogic.Output.Opened()));
        }

        public Type On(in BattleMenuLogic.Input.ResumePressed input)
        {
            Get<IBattleRepo>().SetPaused(PauseReason.Menu, false);
            return To<Closed>();
        }

        public Type On(in BattleMenuLogic.Input.TitlePressed input)
        {
            Get<IBattleRepo>().SetPaused(PauseReason.Menu, false);
            Get<IAppRepo>().RequestGoToMenu();
            return To<Unavailable>();
        }

        public Type On(in BattleMenuLogic.Input.ResultPressed input)
        {
            // 現在のスコアのままゲームオーバーと同じ流れでリザルトへ進む
            Get<IBattleRepo>().SetPaused(PauseReason.Menu, false);
            Get<IBattleRepo>().NotifyGameOver();
            return To<Unavailable>();
        }
    }

    /// <summary>
    /// 使えない（ゲームオーバー後・画面遷移中）
    /// </summary>
    public record Unavailable : BattleMenuState
    {
        public Unavailable()
        {
            this.OnEnter(() => Output(new BattleMenuLogic.Output.Hidden()));
        }
    }
}
