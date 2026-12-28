namespace EternalJourney.SelectUI.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Game.Domain;

/// <summary>
/// ステージ選択UIロジックインターフェース
/// </summary>
public interface ISelectStageUILogic : ILogicBlock;

/// <summary>
/// ステージ選択UIロジック。選んだステージの背景をすぐに見せる
/// </summary>
[Meta]
public partial class SelectStageUILogic : LogicBlock, ISelectStageUILogic
{
    public SelectStageUILogic()
    {
        // ステートを事前確保
        Set(new SelectStageUIState.Idle());
    }

    /// <summary>
    /// 一覧の1行
    /// </summary>
    /// <param name="Label">名前とボス</param>
    /// <param name="ImagePath">絵</param>
    /// <param name="Locked">まだ開いていないか</param>
    public readonly record struct StageRow(string Label, string ImagePath, bool Locked);

    public static StageRow ToRow(StageDefinition stage, bool open) => new(
        $"STAGE {(int)stage.Id + 1}\n{(open ? stage.Name : "？？？")}",
        stage.ImagePath,
        !open);

    /// <summary>
    /// ステージの説明（開いていなければ、開く条件）
    /// </summary>
    public static InfoEntry Describe(StageDefinition stage, bool open)
    {
        string caption = $"STAGE {(int)stage.Id + 1}";
        if (!open)
        {
            string previous = StageCatalog.Previous(stage.Id)?.Name ?? "";
            return new InfoEntry("LOCKED / 未到達", "？？？", "", $"「{previous}」のボスを倒すと、ここへ出撃できる。", Array.Empty<InfoStat>());
        }
        return new InfoEntry(
            caption,
            stage.Name,
            "",
            $"{stage.Description}\nよく出る敵: {stage.FeaturedText}",
            new[]
            {
                new InfoStat("ボス", stage.BossName),
                new InfoStat("敵の強さ", $"x{stage.HpMultiplier:0.0}"),
                new InfoStat("コア", $"x{stage.CoreMultiplier:0.0}"),
            });
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// ステージが押された
        /// </summary>
        public readonly record struct StagePressed(int Index);

        /// <summary>
        /// 決定ボタン押下
        /// </summary>
        public readonly record struct ConfirmPressed;

        /// <summary>
        /// 戻るボタン押下
        /// </summary>
        public readonly record struct BackPressed;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// ステージの一覧
        /// </summary>
        public readonly record struct Initialized(IReadOnlyList<StageRow> Rows);

        /// <summary>
        /// 選択状態の変化
        /// </summary>
        /// <param name="SelectedIndex">選んでいるステージ</param>
        /// <param name="Info">説明パネルの表示内容</param>
        /// <param name="CanConfirm">決定できるか</param>
        public readonly record struct SelectionChanged(int SelectedIndex, IReadOnlyList<InfoEntry> Info, bool CanConfirm);
    }
}

/// <summary>
/// ステージ選択UI状態定義
/// </summary>
[StateDiagram]
public abstract partial record SelectStageUIState : LogicBlockState
{
    /// <summary>
    /// 選択待ち
    /// </summary>
    public record Idle : SelectStageUIState,
        IGet<SelectStageUILogic.Input.StagePressed>,
        IGet<SelectStageUILogic.Input.ConfirmPressed>,
        IGet<SelectStageUILogic.Input.BackPressed>
    {
        /// <summary>
        /// 最後に押したステージ（OnEnterで初期化する）
        /// </summary>
        private int _selected;

        public Idle()
        {
            this.OnEnter(() =>
            {
                // 前回と同じステージを選んだ状態で始める
                IAppRepo appRepo = Get<IAppRepo>();
                Loadout? last = appRepo.IsDebugMode ? appRepo.DebugLoadout : Get<ISaveRepo>().Loadout;
                StageId stage = last?.Stage ?? StageId.Asteroid;
                _selected = CanEnter(stage) ? (int)stage : 0;
                Output(new SelectStageUILogic.Output.Initialized(
                    StageCatalog.All.Select(def => SelectStageUILogic.ToRow(def, CanEnter(def.Id))).ToArray()));
                NotifySelection();
            });
        }

        public Type On(in SelectStageUILogic.Input.StagePressed input)
        {
            if (input.Index < 0 || input.Index >= StageCatalog.All.Count)
            {
                return ToSelf();
            }
            _selected = input.Index;
            StageId stage = StageCatalog.All[_selected].Id;
            if (CanEnter(stage))
            {
                Get<IAppRepo>().SetStage(stage);
            }
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectStageUILogic.Input.ConfirmPressed input)
        {
            StageId stage = StageCatalog.All[_selected].Id;
            if (CanEnter(stage))
            {
                IGameRepo gameRepo = Get<IGameRepo>();
                gameRepo.SetSelectedStage(stage);
                gameRepo.NotifyStageSelected();
            }
            return ToSelf();
        }

        public Type On(in SelectStageUILogic.Input.BackPressed input)
        {
            Get<IGameRepo>().RequestBack();
            return ToSelf();
        }

        private bool CanEnter(StageId stage) => Get<IProgressRepo>().CanEnter(stage);

        private void NotifySelection()
        {
            StageDefinition stage = StageCatalog.All[_selected];
            bool open = CanEnter(stage.Id);
            Output(new SelectStageUILogic.Output.SelectionChanged(
                _selected, new[] { SelectStageUILogic.Describe(stage, open) }, open));
        }
    }
}
