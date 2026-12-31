namespace EternalJourney.ScreenTransition.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Display;

/// <summary>
/// 画面の切り替えロジックインターフェース
/// </summary>
public interface IScreenTransitionLogic : ILogicBlock;

/// <summary>
/// 画面の切り替えの演出。画面を隠す → 隠れている間に中身を入れ替える → 開く、の順に進める
/// </summary>
[Meta]
public partial class ScreenTransitionLogic : LogicBlock, IScreenTransitionLogic
{
    /// <summary>
    /// 隠したまま待つ時間（秒）
    /// </summary>
    public const float HOLD = 0.08f;

    /// <summary>
    /// 1回で進める時間の上限（秒）。中身の入れ替えで処理が重くなっても、開く動きを飛ばさない
    /// </summary>
    public const float MAX_STEP = 1f / 30f;

    public ScreenTransitionLogic()
    {
        // ステートを事前確保
        Set(new ScreenTransitionState.Open());
        Set(new ScreenTransitionState.Closing());
        Set(new ScreenTransitionState.Shut());
        Set(new ScreenTransitionState.Holding());
        Set(new ScreenTransitionState.Opening());
        Set(new Change());
    }

    /// <summary>
    /// 隠し終えるまでの時間（秒）
    /// </summary>
    public static float CloseDuration(ScreenCover cover) => cover == ScreenCover.Black ? 0.3f : 0.24f;

    /// <summary>
    /// 開き終えるまでの時間（秒）
    /// </summary>
    public static float OpenDuration(ScreenCover cover) => cover == ScreenCover.Black ? 0.35f : 0.3f;

    /// <summary>
    /// 進めている切り替え
    /// </summary>
    public sealed class Change
    {
        public ScreenCover Cover { get; set; }

        /// <summary>
        /// 隠れたら行うこと
        /// </summary>
        public Action Covered { get; set; } = () => { };

        /// <summary>
        /// 隠れている割合（0〜1）
        /// </summary>
        public float Amount { get; set; }
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 切り替えを求められた
        /// </summary>
        /// <param name="Cover">隠し方</param>
        /// <param name="Covered">隠れたら行うこと</param>
        public readonly record struct Requested(ScreenCover Cover, Action Covered);

        /// <summary>
        /// 時間経過
        /// </summary>
        public readonly record struct Tick(float Delta);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 演出を始めた・終えた
        /// </summary>
        public readonly record struct ActiveChanged(bool Active);

        /// <summary>
        /// 下の画面への操作を止める・通す
        /// </summary>
        public readonly record struct ShieldChanged(bool Enabled);

        /// <summary>
        /// 隠れている割合（0〜1）が変わった
        /// </summary>
        public readonly record struct CoverChanged(ScreenCover Cover, float Amount);
    }
}

/// <summary>
/// 画面の切り替えの状態定義
/// </summary>
[StateDiagram]
public abstract partial record ScreenTransitionState : LogicBlockState
{
    /// <summary>
    /// 要求の購読。OnEnter は宣言した型に入った時だけ呼ばれ、状態どうしの移動では基底の分が動かないので、各状態から呼ぶ
    /// </summary>
    protected void Listen() => Get<IAppRepo>().TransitionRequested += OnRequested;

    protected void Unlisten() => Get<IAppRepo>().TransitionRequested -= OnRequested;

    /// <summary>
    /// 隠し始めてから開き始めるまでに来た要求は、どの状態も受けないので捨てられる（ボタンの連打で二重に進まない）
    /// </summary>
    private void OnRequested(ScreenCover cover, Action covered) => Input(new ScreenTransitionLogic.Input.Requested(cover, covered));

    protected ScreenTransitionLogic.Change Change => Get<ScreenTransitionLogic.Change>();

    protected Type Accept(ScreenTransitionLogic.Input.Requested request)
    {
        Change.Cover = request.Cover;
        Change.Covered = request.Covered;
        return To<Closing>();
    }

    /// <summary>
    /// 隠れている割合を動かす
    /// </summary>
    protected void Move(float amount)
    {
        Change.Amount = Math.Clamp(amount, 0f, 1f);
        Output(new ScreenTransitionLogic.Output.CoverChanged(Change.Cover, Change.Amount));
    }

    protected static float Step(float delta) => Math.Min(delta, ScreenTransitionLogic.MAX_STEP);

    /// <summary>
    /// 開いている（何も出していない）
    /// </summary>
    public record Open : ScreenTransitionState, IGet<ScreenTransitionLogic.Input.Requested>
    {
        public Open()
        {
            this.OnEnter(Listen);
            this.OnEnter(() =>
            {
                Change.Amount = 0f;
                Output(new ScreenTransitionLogic.Output.ActiveChanged(false));
            });
            this.OnExit(() => Output(new ScreenTransitionLogic.Output.ActiveChanged(true)));
            this.OnExit(Unlisten);
        }

        public Type On(in ScreenTransitionLogic.Input.Requested input) => Accept(input);
    }

    /// <summary>
    /// 隠している
    /// </summary>
    public record Closing : ScreenTransitionState, IGet<ScreenTransitionLogic.Input.Tick>
    {
        public Closing()
        {
            this.OnEnter(Listen);
            this.OnEnter(() =>
            {
                Output(new ScreenTransitionLogic.Output.ShieldChanged(true));
                Move(Change.Amount);
            });
            this.OnExit(Unlisten);
        }

        public Type On(in ScreenTransitionLogic.Input.Tick input)
        {
            Move(Change.Amount + Step(input.Delta) / ScreenTransitionLogic.CloseDuration(Change.Cover));
            return Change.Amount >= 1f ? To<Shut>() : ToSelf();
        }
    }

    /// <summary>
    /// 隠し終えた。隠れた絵が画面に出てから（次のフレームで）中身を入れ替える
    /// </summary>
    public record Shut : ScreenTransitionState, IGet<ScreenTransitionLogic.Input.Tick>
    {
        public Shut()
        {
            this.OnEnter(Listen);
            this.OnExit(Unlisten);
        }

        public Type On(in ScreenTransitionLogic.Input.Tick input)
        {
            Change.Covered();
            Change.Covered = () => { };
            return To<Holding>();
        }
    }

    /// <summary>
    /// 入れ替えた画面が落ち着くのを、隠したまま少し待つ
    /// </summary>
    public record Holding : ScreenTransitionState, IGet<ScreenTransitionLogic.Input.Tick>
    {
        // 可変フィールドは OnEnter で初期化する
        private float _elapsed;

        public Holding()
        {
            this.OnEnter(Listen);
            this.OnEnter(() => _elapsed = 0f);
            this.OnExit(Unlisten);
        }

        public Type On(in ScreenTransitionLogic.Input.Tick input)
        {
            _elapsed += Step(input.Delta);
            return _elapsed >= ScreenTransitionLogic.HOLD ? To<Opening>() : ToSelf();
        }
    }

    /// <summary>
    /// 開いている途中（下の画面はもう操作でき、次の切り替えも受け付ける）
    /// </summary>
    public record Opening : ScreenTransitionState, IGet<ScreenTransitionLogic.Input.Tick>, IGet<ScreenTransitionLogic.Input.Requested>
    {
        public Opening()
        {
            this.OnEnter(Listen);
            this.OnEnter(() => Output(new ScreenTransitionLogic.Output.ShieldChanged(false)));
            this.OnExit(Unlisten);
        }

        public Type On(in ScreenTransitionLogic.Input.Tick input)
        {
            Move(Change.Amount - Step(input.Delta) / ScreenTransitionLogic.OpenDuration(Change.Cover));
            return Change.Amount <= 0f ? To<Open>() : ToSelf();
        }

        public Type On(in ScreenTransitionLogic.Input.Requested input) => Accept(input);
    }
}
