namespace EternalJourney.LaunchMovie.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Launch;
using EternalJourney.Game.Domain;

/// <summary>
/// 出撃ムービーロジックインターフェース
/// </summary>
public interface ILaunchMovieLogic : ILogicBlock;

/// <summary>
/// 出撃・不時着ムービーの進行（再生 → 画面を溶かしてバトルや結果画面へつなぐ → 片付け）
/// </summary>
[Meta]
public partial class LaunchMovieLogic : LogicBlock, ILaunchMovieLogic
{
    public LaunchMovieLogic()
    {
        // ステートを事前確保
        Set(new LaunchMovieState.Idle());
        Set(new LaunchMovieState.Playing());
        Set(new LaunchMovieState.Dissolving());
    }

    /// <summary>
    /// バトルの画面へ溶けていく時間（秒）
    /// </summary>
    public const float DISSOLVE_DURATION = 0.5f;

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 再生を始める
        /// </summary>
        /// <param name="Scene">ムービーの種類</param>
        /// <param name="Duration">長さ（秒）</param>
        public readonly record struct Play(LaunchScene Scene, float Duration);

        /// <summary>
        /// 時間が進んだ
        /// </summary>
        public readonly record struct Process(float Delta);

        /// <summary>
        /// 飛ばす
        /// </summary>
        public readonly record struct Skip;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 舞台を組み立てて映し始める
        /// </summary>
        /// <param name="Scene">ムービーの種類</param>
        /// <param name="ShipModelPath">乗っている船の立体モデル</param>
        public readonly record struct Opened(LaunchScene Scene, string ShipModelPath);

        /// <summary>
        /// 再生位置（秒）
        /// </summary>
        public readonly record struct Advanced(float Time);

        /// <summary>
        /// 画面の濃さ（1 = ムービーだけ、0 = 消えた）
        /// </summary>
        public readonly record struct OpacityChanged(float Opacity);

        /// <summary>
        /// 舞台を片付ける
        /// </summary>
        public readonly record struct Closed;
    }
}

/// <summary>
/// 出撃ムービーの状態定義
/// </summary>
[StateDiagram]
public abstract partial record LaunchMovieState : LogicBlockState
{
    /// <summary>
    /// 何も映していない
    /// </summary>
    public record Idle : LaunchMovieState, IGet<LaunchMovieLogic.Input.Play>
    {
        public Type On(in LaunchMovieLogic.Input.Play input)
        {
            Playing playing = Get<Playing>();
            playing.Scene = input.Scene;
            playing.Duration = input.Duration;
            return To<Playing>();
        }
    }

    /// <summary>
    /// 再生中
    /// </summary>
    public record Playing : LaunchMovieState, IGet<LaunchMovieLogic.Input.Process>, IGet<LaunchMovieLogic.Input.Skip>
    {
        /// <summary>
        /// ムービーの種類（遷移前に設定する）
        /// </summary>
        public LaunchScene Scene { get; set; }

        /// <summary>
        /// 長さ（秒。遷移前に設定する）
        /// </summary>
        public float Duration { get; set; }

        private float _time;

        public Playing()
        {
            this.OnEnter(() =>
            {
                _time = 0f;
                Output(new LaunchMovieLogic.Output.Opened(Scene, Get<IProgressRepo>().Ship.ModelPath));
                Output(new LaunchMovieLogic.Output.OpacityChanged(1f));
                Output(new LaunchMovieLogic.Output.Advanced(0f));
            });
        }

        public Type On(in LaunchMovieLogic.Input.Process input)
        {
            _time = Math.Min(Duration, _time + input.Delta);
            Output(new LaunchMovieLogic.Output.Advanced(_time));
            return _time >= Duration ? To<Dissolving>() : ToSelf();
        }

        public Type On(in LaunchMovieLogic.Input.Skip input) => To<Dissolving>();
    }

    /// <summary>
    /// 最後の絵を残したまま、次の画面（出撃ならバトル、不時着なら結果）へ溶けていく
    /// </summary>
    public record Dissolving : LaunchMovieState, IGet<LaunchMovieLogic.Input.Process>
    {
        private float _elapsed;

        public Dissolving()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                if (CrashCatalog.IsCrash(Get<Playing>().Scene))
                {
                    Get<IGameRepo>().NotifyCrashFinished();
                }
                else
                {
                    Get<IGameRepo>().NotifyLaunchFinished();
                }
            });
        }

        public Type On(in LaunchMovieLogic.Input.Process input)
        {
            _elapsed += input.Delta;
            Output(new LaunchMovieLogic.Output.OpacityChanged(Math.Max(0f, 1f - _elapsed / LaunchMovieLogic.DISSOLVE_DURATION)));
            if (_elapsed < LaunchMovieLogic.DISSOLVE_DURATION)
            {
                return ToSelf();
            }
            Output(new LaunchMovieLogic.Output.Closed());
            return To<Idle>();
        }
    }
}
