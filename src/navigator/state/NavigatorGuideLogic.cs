namespace EternalJourney.Navigator.State;

using System;
using System.Collections.Generic;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Cores.Models.Navigators;

/// <summary>
/// 指揮官用AIの案内ロジックインターフェース
/// </summary>
public interface INavigatorGuideLogic : ILogicBlock;

/// <summary>
/// 指揮官用AIの案内ロジック。選択画面ごとに、何を選ぶ場面かを話す
/// </summary>
[Meta]
public partial class NavigatorGuideLogic : LogicBlock, INavigatorGuideLogic
{
    public NavigatorGuideLogic()
    {
        // ステートを事前確保
        Set(new NavigatorGuideState.Away());
        Set(new NavigatorGuideState.Guiding());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 選択画面が開いた
        /// </summary>
        public readonly record struct Guide(NavigatorGuidance Guidance);

        /// <summary>
        /// 選択画面が終わった
        /// </summary>
        public readonly record struct Dismiss;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 画面に現れる
        /// </summary>
        public readonly record struct Appeared;

        /// <summary>
        /// 案内を話す
        /// </summary>
        /// <param name="Name">名前</param>
        /// <param name="Line">言葉</param>
        public readonly record struct Spoken(string Name, string Line);

        /// <summary>
        /// 画面から去る
        /// </summary>
        public readonly record struct Left;
    }
}

/// <summary>
/// 指揮官用AIの案内の状態定義
/// </summary>
[StateDiagram]
public abstract partial record NavigatorGuideState : LogicBlockState, IGet<NavigatorGuideLogic.Input.Guide>
{
    public Type On(in NavigatorGuideLogic.Input.Guide input)
    {
        IReadOnlyList<string> lines = NavigatorCatalog.Lines(input.Guidance);
        Output(new NavigatorGuideLogic.Output.Spoken(NavigatorCatalog.NAME, lines[Get<Random>().Next(lines.Count)]));
        return To<Guiding>();
    }

    /// <summary>
    /// 出番を待っている
    /// </summary>
    public record Away : NavigatorGuideState;

    /// <summary>
    /// 選択画面で案内している
    /// </summary>
    public record Guiding : NavigatorGuideState, IGet<NavigatorGuideLogic.Input.Dismiss>
    {
        public Guiding()
        {
            this.OnEnter(() => Output(new NavigatorGuideLogic.Output.Appeared()));
            this.OnExit(() => Output(new NavigatorGuideLogic.Output.Left()));
        }

        public Type On(in NavigatorGuideLogic.Input.Dismiss input) => To<Away>();
    }
}
