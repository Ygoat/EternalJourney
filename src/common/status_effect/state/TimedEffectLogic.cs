namespace EternalJourney.Common.StatusEffect.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

/// <summary>
/// 時間で切れる状態異常のロジックインターフェース
/// </summary>
public interface ITimedEffectLogic : ILogicBlock;

/// <summary>
/// 時間で切れる状態異常のロジック（掛かる → 時間切れ・解除で戻る。重ねがけで時間を延長）
/// </summary>
[Meta]
public partial class TimedEffectLogic : LogicBlock, ITimedEffectLogic
{
    public TimedEffectLogic()
    {
        // ステートを事前確保
        Set(new TimedEffectState.Inactive());
        Set(new TimedEffectState.Active());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 掛ける
        /// </summary>
        public readonly record struct Apply(float Duration);

        /// <summary>
        /// 時間経過
        /// </summary>
        public readonly record struct Process(float Delta);

        /// <summary>
        /// 解除する
        /// </summary>
        public readonly record struct Remove;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 掛かった
        /// </summary>
        public readonly record struct Started;

        /// <summary>
        /// 切れた
        /// </summary>
        public readonly record struct Ended;
    }
}

/// <summary>
/// 時間で切れる状態異常の状態定義
/// </summary>
[StateDiagram]
public abstract partial record TimedEffectState : LogicBlockState
{
    /// <summary>
    /// 掛かっていない
    /// </summary>
    public record Inactive : TimedEffectState, IGet<TimedEffectLogic.Input.Apply>
    {
        public Type On(in TimedEffectLogic.Input.Apply input)
        {
            Get<Active>().Remaining = input.Duration;
            return To<Active>();
        }
    }

    /// <summary>
    /// 掛かっている
    /// </summary>
    public record Active : TimedEffectState,
        IGet<TimedEffectLogic.Input.Apply>,
        IGet<TimedEffectLogic.Input.Process>,
        IGet<TimedEffectLogic.Input.Remove>
    {
        /// <summary>
        /// 残り時間（秒）
        /// </summary>
        public float Remaining { get; set; }

        public Active()
        {
            this.OnEnter(() => Output(new TimedEffectLogic.Output.Started()));
            this.OnExit(() => Output(new TimedEffectLogic.Output.Ended()));
        }

        /// <summary>
        /// 重ねがけは残り時間を長い方に合わせる
        /// </summary>
        public Type On(in TimedEffectLogic.Input.Apply input)
        {
            Remaining = Math.Max(Remaining, input.Duration);
            return ToSelf();
        }

        public Type On(in TimedEffectLogic.Input.Process input)
        {
            Remaining -= input.Delta;
            return Remaining <= 0f ? To<Inactive>() : ToSelf();
        }

        public Type On(in TimedEffectLogic.Input.Remove input) => To<Inactive>();
    }
}
