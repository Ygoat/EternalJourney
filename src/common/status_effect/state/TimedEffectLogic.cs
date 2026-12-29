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
        /// <param name="Duration">効果時間（秒）</param>
        /// <param name="TickInterval">Ticked を出す間隔（秒。0 なら出さない）</param>
        public readonly record struct Apply(float Duration, float TickInterval = 0f);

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
        /// 掛かっている間に、一定の間隔が過ぎた
        /// </summary>
        public readonly record struct Ticked;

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
            Active active = Get<Active>();
            active.Remaining = input.Duration;
            active.TickInterval = input.TickInterval;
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

        /// <summary>
        /// Ticked を出す間隔（秒。0 なら出さない）
        /// </summary>
        public float TickInterval { get; set; }

        /// <summary>
        /// 前回の Ticked からの経過時間（OnEnterで初期化する）
        /// </summary>
        private float _sinceTick;

        public Active()
        {
            this.OnEnter(() =>
            {
                _sinceTick = 0f;
                Output(new TimedEffectLogic.Output.Started());
            });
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
            _sinceTick += input.Delta;
            if (TickInterval > 0f && _sinceTick >= TickInterval)
            {
                _sinceTick -= TickInterval;
                Output(new TimedEffectLogic.Output.Ticked());
            }
            return Remaining <= 0f ? To<Inactive>() : ToSelf();
        }

        public Type On(in TimedEffectLogic.Input.Remove input) => To<Inactive>();
    }
}
