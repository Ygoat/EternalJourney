namespace EternalJourney.BuildEditor.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Display;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Game.Domain;

/// <summary>
/// ビルドの編成で順に選ぶもの
/// </summary>
public enum BuildStep
{
    Stage,
    Weapon,
    Skill,
    SpSkill,
    Crew,
}

/// <summary>
/// ビルドの編成ロジックインターフェース
/// </summary>
public interface IBuildEditorLogic : ILogicBlock;

/// <summary>
/// ビルドの編成ロジック。出撃のときと同じ選択画面を順に出し、選び終えたら枠に保存する
/// </summary>
[Meta]
public partial class BuildEditorLogic : LogicBlock, IBuildEditorLogic
{
    public BuildEditorLogic()
    {
        // ステートを事前確保
        Set(new BuildEditorState.Closed());
        Set(new BuildEditorState.StageStep());
        Set(new BuildEditorState.WeaponStep());
        Set(new BuildEditorState.SkillStep());
        Set(new BuildEditorState.SpSkillStep());
        Set(new BuildEditorState.CrewStep());
        Set(new Session());
    }

    /// <summary>
    /// 編成している間だけ覚えておくこと
    /// </summary>
    public sealed class Session
    {
        /// <summary>
        /// 保存する枠
        /// </summary>
        public int Slot { get; set; }

        /// <summary>
        /// 開く前の背景（ステージ選びで変わるので、閉じるときに戻す）
        /// </summary>
        public StageId Backdrop { get; set; }
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 開く
        /// </summary>
        public readonly record struct Requested(int Slot);

        /// <summary>
        /// 今の画面で選び終えた
        /// </summary>
        public readonly record struct Chosen;

        /// <summary>
        /// 前の画面へ戻る
        /// </summary>
        public readonly record struct Back;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 選択画面を用意して開く
        /// </summary>
        public readonly record struct Opened;

        /// <summary>
        /// 出している選択画面が変わった
        /// </summary>
        public readonly record struct StepShown(BuildStep Step);

        /// <summary>
        /// 閉じて、選択画面を片付ける
        /// </summary>
        public readonly record struct Closed;
    }
}

/// <summary>
/// ビルドの編成の状態定義
/// </summary>
[StateDiagram]
public abstract partial record BuildEditorState : LogicBlockState
{
    /// <summary>
    /// 格納庫の扉を閉め、隠れている間に次の画面へ進む
    /// </summary>
    protected void Cross(Action next) => Get<IAppRepo>().PlayTransition(ScreenCover.Door, next);

    /// <summary>
    /// 閉じている
    /// </summary>
    public record Closed : BuildEditorState, IGet<BuildEditorLogic.Input.Requested>
    {
        public Closed()
        {
            this.OnEnter(() => Get<IAppRepo>().BuildEditRequested += OnRequested);
            this.OnExit(() => Get<IAppRepo>().BuildEditRequested -= OnRequested);
        }

        private void OnRequested(int slot) => Cross(() => Input(new BuildEditorLogic.Input.Requested(slot)));

        public Type On(in BuildEditorLogic.Input.Requested input)
        {
            BuildEditorLogic.Session session = Get<BuildEditorLogic.Session>();
            session.Slot = input.Slot;
            session.Backdrop = Get<IAppRepo>().Stage.Value;
            // 今入っている中身を、選んだ状態から始める
            Get<IGameRepo>().SetDraft(Get<ISaveRepo>().Builds[input.Slot]);
            Output(new BuildEditorLogic.Output.Opened());
            return To<StageStep>();
        }
    }

    /// <summary>
    /// 選んでいる途中（選択画面が1つ出ている）
    /// </summary>
    public abstract record Editing : BuildEditorState,
        IGet<BuildEditorLogic.Input.Chosen>,
        IGet<BuildEditorLogic.Input.Back>
    {
        /// <summary>
        /// 選択画面を出す。OnEnter は宣言した型に入った時だけ呼ばれ、段どうしの移動では基底の分が動かないので、各段から呼ぶ
        /// </summary>
        protected void Begin(BuildStep step)
        {
            Get<IGameRepo>().BackRequested += OnBackRequested;
            Output(new BuildEditorLogic.Output.StepShown(step));
        }

        protected void End() => Get<IGameRepo>().BackRequested -= OnBackRequested;

        protected void OnChosen() => Cross(() => Input(new BuildEditorLogic.Input.Chosen()));

        private void OnBackRequested() => Cross(() => Input(new BuildEditorLogic.Input.Back()));

        public abstract Type On(in BuildEditorLogic.Input.Chosen input);

        public abstract Type On(in BuildEditorLogic.Input.Back input);

        protected Type Close()
        {
            Get<IAppRepo>().SetStage(Get<BuildEditorLogic.Session>().Backdrop);
            Output(new BuildEditorLogic.Output.Closed());
            return To<Closed>();
        }
    }

    /// <summary>
    /// ステージを選んでいる
    /// </summary>
    public record StageStep : Editing
    {
        public StageStep()
        {
            this.OnEnter(() => Get<IGameRepo>().StageSelected += OnChosen);
            this.OnEnter(() => Begin(BuildStep.Stage));
            this.OnExit(End);
            this.OnExit(() => Get<IGameRepo>().StageSelected -= OnChosen);
        }

        public override Type On(in BuildEditorLogic.Input.Chosen input) => To<WeaponStep>();

        /// <summary>
        /// 最初の画面から戻ると、保存せずに閉じる
        /// </summary>
        public override Type On(in BuildEditorLogic.Input.Back input) => Close();
    }

    /// <summary>
    /// 武器を選んでいる
    /// </summary>
    public record WeaponStep : Editing
    {
        public WeaponStep()
        {
            this.OnEnter(() => Get<IGameRepo>().WeaponSelected += OnChosen);
            this.OnEnter(() => Begin(BuildStep.Weapon));
            this.OnExit(End);
            this.OnExit(() => Get<IGameRepo>().WeaponSelected -= OnChosen);
        }

        public override Type On(in BuildEditorLogic.Input.Chosen input) => To<SkillStep>();

        public override Type On(in BuildEditorLogic.Input.Back input) => To<StageStep>();
    }

    /// <summary>
    /// スキルを選んでいる
    /// </summary>
    public record SkillStep : Editing
    {
        public SkillStep()
        {
            this.OnEnter(() => Get<IGameRepo>().SkillSelected += OnChosen);
            this.OnEnter(() => Begin(BuildStep.Skill));
            this.OnExit(End);
            this.OnExit(() => Get<IGameRepo>().SkillSelected -= OnChosen);
        }

        public override Type On(in BuildEditorLogic.Input.Chosen input) => To<SpSkillStep>();

        public override Type On(in BuildEditorLogic.Input.Back input) => To<WeaponStep>();
    }

    /// <summary>
    /// SPスキルを選んでいる
    /// </summary>
    public record SpSkillStep : Editing
    {
        public SpSkillStep()
        {
            this.OnEnter(() => Get<IGameRepo>().SpSkillSelected += OnChosen);
            this.OnEnter(() => Begin(BuildStep.SpSkill));
            this.OnExit(End);
            this.OnExit(() => Get<IGameRepo>().SpSkillSelected -= OnChosen);
        }

        public override Type On(in BuildEditorLogic.Input.Chosen input) => To<CrewStep>();

        public override Type On(in BuildEditorLogic.Input.Back input) => To<SkillStep>();
    }

    /// <summary>
    /// クルーを選んでいる
    /// </summary>
    public record CrewStep : Editing
    {
        public CrewStep()
        {
            this.OnEnter(() => Get<IGameRepo>().CrewSelected += OnChosen);
            this.OnEnter(() => Begin(BuildStep.Crew));
            this.OnExit(End);
            this.OnExit(() => Get<IGameRepo>().CrewSelected -= OnChosen);
        }

        /// <summary>
        /// 選び終えたので、枠に保存して閉じる
        /// </summary>
        public override Type On(in BuildEditorLogic.Input.Chosen input)
        {
            Get<ISaveRepo>().SetBuild(Get<BuildEditorLogic.Session>().Slot, Get<IGameRepo>().ToLoadout());
            return Close();
        }

        public override Type On(in BuildEditorLogic.Input.Back input) => To<SpSkillStep>();
    }
}
