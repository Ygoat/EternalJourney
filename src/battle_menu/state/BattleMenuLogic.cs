namespace EternalJourney.BattleMenu.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Ui;

/// <summary>
/// バトルメニューロジックインターフェース
/// </summary>
public interface IBattleMenuLogic : ILogicBlock;

/// <summary>
/// バトルメニューのタブ
/// </summary>
public enum BattleMenuTab
{
    /// <summary>音量などの設定と、バトルをやめる操作</summary>
    System,

    /// <summary>研究で得た効果の一覧</summary>
    Battle,
}

/// <summary>
/// バトルメニューロジック（一時停止・タブの切り替え・タイトルへ戻る・リザルトへ進む）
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
        /// タブの押下
        /// </summary>
        public readonly record struct TabPressed(BattleMenuTab Tab);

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
        /// 開いているタブの変化
        /// </summary>
        public readonly record struct TabChanged(BattleMenuTab Tab);

        /// <summary>
        /// 研究で得た効果の一覧
        /// </summary>
        public readonly record struct ResearchShown(IReadOnlyList<InfoEntry> Entries);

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
        IGet<BattleMenuLogic.Input.TabPressed>,
        IGet<BattleMenuLogic.Input.ResumePressed>,
        IGet<BattleMenuLogic.Input.TitlePressed>,
        IGet<BattleMenuLogic.Input.ResultPressed>
    {
        public Open()
        {
            this.OnEnter(() =>
            {
                Output(new BattleMenuLogic.Output.TabChanged(BattleMenuTab.System));
                Output(new BattleMenuLogic.Output.Opened());
            });
        }

        public Type On(in BattleMenuLogic.Input.TabPressed input)
        {
            Output(new BattleMenuLogic.Output.TabChanged(input.Tab));
            if (input.Tab == BattleMenuTab.Battle)
            {
                // 開いている間はバトルが止まっていて増えないので、開いたときの内容を出せばよい
                IReadOnlyList<AcquiredResearch> items = AcquiredResearch.Merge(Get<IBattleRepo>().AcquiredCards.Value);
                Output(new BattleMenuLogic.Output.ResearchShown(
                    items.Count == 0 ? new[] { AcquiredResearch.Guide } : items.Select(item => item.ToInfo()).ToArray()));
            }
            return ToSelf();
        }

        public Type On(in BattleMenuLogic.Input.ResumePressed input)
        {
            Get<IBattleRepo>().SetPaused(PauseReason.Menu, false);
            return To<Closed>();
        }

        /// <summary>
        /// 暗転している間に戦闘が進まないよう、止めたまま戻る（一時停止は、戦闘が片付くときに解ける）
        /// </summary>
        public Type On(in BattleMenuLogic.Input.TitlePressed input)
        {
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
