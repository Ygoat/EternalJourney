namespace EternalJourney.Options.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Stages;

/// <summary>
/// オプション画面のロジックインターフェース
/// </summary>
public interface IOptionsLogic : ILogicBlock;

/// <summary>
/// タイトルから開くオプション画面の開閉と、データ消去の確認を決めるロジック（設定の中身は OptionsPanel が持つ）
/// </summary>
[Meta]
public partial class OptionsLogic : LogicBlock, IOptionsLogic
{
    public OptionsLogic()
    {
        // ステートを事前確保
        Set(new OptionsState.Closed());
        Set(new OptionsState.Open());
        Set(new OptionsState.EraseAsked());
        Set(new OptionsState.EraseAskedAgain());
    }

    /// <summary>
    /// 消去の確認の内容
    /// </summary>
    /// <param name="Question">問いかけ</param>
    /// <param name="Detail">消えるものの説明</param>
    /// <param name="YesText">進むボタンの文字</param>
    /// <param name="NoText">やめるボタンの文字</param>
    /// <param name="YesFirst">進むボタンを左に置くか（2回目は左右を入れ替え、連打で通り過ぎないようにする）</param>
    public sealed record ErasePrompt(string Question, string Detail, string YesText, string NoText, bool YesFirst);

    /// <summary>
    /// 1回目の確認
    /// </summary>
    public static readonly ErasePrompt FirstPrompt = new(
        "良いですか？",
        "記録・コア・強化・解放・実績・前回の編成がすべて消え、最初からになります。音量などの設定は残ります。",
        "はい", "やめる", YesFirst: false);

    /// <summary>
    /// 2回目の確認
    /// </summary>
    public static readonly ErasePrompt FinalPrompt = new(
        "後悔はないですか？",
        "消したデータは、もう元に戻せません。",
        "消去する", "やめる", YesFirst: true);

    /// <summary>
    /// 消去し終えた知らせ
    /// </summary>
    public const string ERASED_NOTICE = "データを消去しました";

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

        /// <summary>
        /// データ消去ボタンを押した
        /// </summary>
        public readonly record struct ErasePressed;

        /// <summary>
        /// 確認で「進む」を押した
        /// </summary>
        public readonly record struct Confirmed;

        /// <summary>
        /// 確認で「やめる」を押した
        /// </summary>
        public readonly record struct Cancelled;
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

        /// <summary>
        /// 確認の表示が変わった（null なら設定の画面に戻す）
        /// </summary>
        public readonly record struct PromptChanged(ErasePrompt? Prompt);

        /// <summary>
        /// 知らせの文が変わった（空なら出さない）
        /// </summary>
        public readonly record struct NoticeChanged(string Text);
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
    public record Open : OptionsState, IGet<OptionsLogic.Input.ClosePressed>, IGet<OptionsLogic.Input.ErasePressed>
    {
        /// <summary>
        /// 次に開いたときに出す知らせ（出したら空に戻す）
        /// </summary>
        public string Notice { get; set; } = "";

        public Open()
        {
            this.OnEnter(() =>
            {
                Output(new OptionsLogic.Output.PromptChanged(null));
                Output(new OptionsLogic.Output.NoticeChanged(Notice));
                Notice = "";
            });
        }

        public Type On(in OptionsLogic.Input.ClosePressed input) => To<Closed>();

        public Type On(in OptionsLogic.Input.ErasePressed input) => To<EraseAsked>();
    }

    /// <summary>
    /// データを消してよいか、1回目の確認をしている
    /// </summary>
    public record EraseAsked : OptionsState, IGet<OptionsLogic.Input.Confirmed>, IGet<OptionsLogic.Input.Cancelled>
    {
        public EraseAsked()
        {
            this.OnEnter(() => Output(new OptionsLogic.Output.PromptChanged(OptionsLogic.FirstPrompt)));
        }

        public Type On(in OptionsLogic.Input.Confirmed input) => To<EraseAskedAgain>();

        public Type On(in OptionsLogic.Input.Cancelled input) => To<Open>();
    }

    /// <summary>
    /// 2回目の確認をしている（ここで進むと消える）
    /// </summary>
    public record EraseAskedAgain : OptionsState, IGet<OptionsLogic.Input.Confirmed>, IGet<OptionsLogic.Input.Cancelled>
    {
        public EraseAskedAgain()
        {
            this.OnEnter(() => Output(new OptionsLogic.Output.PromptChanged(OptionsLogic.FinalPrompt)));
        }

        public Type On(in OptionsLogic.Input.Confirmed input)
        {
            Get<IProgressRepo>().EraseAll();
            // タイトルの背景も、最初のステージに戻す
            Get<IAppRepo>().SetStage(StageId.Asteroid);
            Get<Open>().Notice = OptionsLogic.ERASED_NOTICE;
            return To<Open>();
        }

        public Type On(in OptionsLogic.Input.Cancelled input) => To<Open>();
    }
}
