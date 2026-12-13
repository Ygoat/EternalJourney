namespace EternalJourney.Menu.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

/// <summary>
/// タイトル画面ロジックインターフェース
/// </summary>
public interface IMenuLogic : ILogicBlock;

/// <summary>
/// タイトル画面の演出の順番を決めるロジック。
/// ロゴのフェードイン → ボタンのフェードイン → デモ戦闘の開始（画面タップで演出を飛ばせる）
/// </summary>
[Meta]
public partial class MenuLogic : LogicBlock, IMenuLogic
{
    public MenuLogic()
    {
        // ステートを事前確保
        Set(new MenuState.Inactive());
        Set(new MenuState.LogoIntro());
        Set(new MenuState.ButtonsIntro());
        Set(new MenuState.Ready());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// タイトル画面が表示された
        /// </summary>
        public readonly record struct Shown;

        /// <summary>
        /// タイトル画面が隠れた
        /// </summary>
        public readonly record struct Hidden;

        /// <summary>
        /// ロゴのフェードインが終わった
        /// </summary>
        public readonly record struct LogoShown;

        /// <summary>
        /// ボタンのフェードインが終わった
        /// </summary>
        public readonly record struct ButtonsShown;

        /// <summary>
        /// 演出を飛ばす（画面タップ）
        /// </summary>
        public readonly record struct Skip;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 演出前の状態に戻す（ロゴ・ボタンを隠し、デモを止める）
        /// </summary>
        public readonly record struct Reset;

        /// <summary>
        /// ロゴをフェードインする
        /// </summary>
        public readonly record struct FadeInLogo;

        /// <summary>
        /// ボタンをフェードインする
        /// </summary>
        public readonly record struct FadeInButtons;

        /// <summary>
        /// ロゴとボタンをすぐに出しきる
        /// </summary>
        public readonly record struct ShowAllNow;

        /// <summary>
        /// 背景のデモ戦闘を始める
        /// </summary>
        public readonly record struct StartDemo;
    }
}

/// <summary>
/// タイトル画面状態定義
/// </summary>
[StateDiagram]
public abstract partial record MenuState : LogicBlockState
{
    /// <summary>
    /// 非表示
    /// </summary>
    public record Inactive : MenuState, IGet<MenuLogic.Input.Shown>
    {
        public Inactive()
        {
            this.OnEnter(() => Output(new MenuLogic.Output.Reset()));
        }

        public Type On(in MenuLogic.Input.Shown input) => To<LogoIntro>();
    }

    /// <summary>
    /// 表示中（隠れたら最初に戻る）
    /// </summary>
    public abstract record Showing : MenuState, IGet<MenuLogic.Input.Hidden>
    {
        public Type On(in MenuLogic.Input.Hidden input) => To<Inactive>();
    }

    /// <summary>
    /// ロゴのフェードイン中
    /// </summary>
    public record LogoIntro : Showing, IGet<MenuLogic.Input.LogoShown>, IGet<MenuLogic.Input.Skip>
    {
        public LogoIntro()
        {
            this.OnEnter(() => Output(new MenuLogic.Output.FadeInLogo()));
        }

        public Type On(in MenuLogic.Input.LogoShown input) => To<ButtonsIntro>();

        public Type On(in MenuLogic.Input.Skip input)
        {
            Output(new MenuLogic.Output.ShowAllNow());
            return To<Ready>();
        }
    }

    /// <summary>
    /// ボタンのフェードイン中
    /// </summary>
    public record ButtonsIntro : Showing, IGet<MenuLogic.Input.ButtonsShown>, IGet<MenuLogic.Input.Skip>
    {
        public ButtonsIntro()
        {
            this.OnEnter(() => Output(new MenuLogic.Output.FadeInButtons()));
        }

        public Type On(in MenuLogic.Input.ButtonsShown input) => To<Ready>();

        public Type On(in MenuLogic.Input.Skip input)
        {
            Output(new MenuLogic.Output.ShowAllNow());
            return To<Ready>();
        }
    }

    /// <summary>
    /// 操作可能（背景でデモ戦闘が流れる）
    /// </summary>
    public record Ready : Showing
    {
        public Ready()
        {
            this.OnEnter(() => Output(new MenuLogic.Output.StartDemo()));
        }
    }
}
