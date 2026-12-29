namespace EternalJourney.Options.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;

/// <summary>
/// オプション画面のロジックインターフェース
/// </summary>
public interface IOptionsLogic : ILogicBlock;

/// <summary>
/// タイトルから開くオプション画面の開閉を決めるロジック（設定の中身は OptionsPanel が持つ）
/// </summary>
[Meta]
public partial class OptionsLogic : LogicBlock, IOptionsLogic
{
    public OptionsLogic()
    {
        // ステートを事前確保
        Set(new OptionsState.Closed());
        Set(new OptionsState.Open());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 開くよう求められた
        /// </summary>
        public readonly record struct Requested;

        /// <summary>
        /// 閉じるボタンを押した
        /// </summary>
        public readonly record struct ClosePressed;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 画面の表示が変わった
        /// </summary>
        public readonly record struct VisibilityChanged(bool Visible);
    }
}

/// <summary>
/// オプション画面の状態定義
/// </summary>
[StateDiagram]
public abstract partial record OptionsState : LogicBlockState
{
    /// <summary>
    /// 閉じている
    /// </summary>
    public record Closed : OptionsState, IGet<OptionsLogic.Input.Requested>
    {
        public Closed()
        {
            this.OnEnter(() =>
            {
                Get<IAppRepo>().OptionsRequested += OnRequested;
                Output(new OptionsLogic.Output.VisibilityChanged(false));
            });
            this.OnExit(() =>
            {
                Output(new OptionsLogic.Output.VisibilityChanged(true));
                Get<IAppRepo>().OptionsRequested -= OnRequested;
            });
        }

        private void OnRequested() => Input(new OptionsLogic.Input.Requested());

        public Type On(in OptionsLogic.Input.Requested input) => To<Open>();
    }

    /// <summary>
    /// 開いている
    /// </summary>
    public record Open : OptionsState, IGet<OptionsLogic.Input.ClosePressed>
    {
        public Type On(in OptionsLogic.Input.ClosePressed input) => To<Closed>();
    }
}
