namespace EternalJourney.SelectUI.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Game.Domain;

/// <summary>
/// SPスキル選択UIロジックインターフェース
/// </summary>
public interface ISelectSpSkillUILogic : ILogicBlock;

/// <summary>
/// SPスキル選択UIロジック（SPスキルは1つだけ選択できる）
/// </summary>
[Meta]
public partial class SelectSpSkillUILogic : LogicBlock, ISelectSpSkillUILogic
{
    public SelectSpSkillUILogic()
    {
        // ステートを事前確保
        Set(new SelectSpSkillUIState.Idle());
    }

    /// <summary>
    /// 未選択時の案内
    /// </summary>
    public static readonly InfoEntry Guide = InfoEntry.Guide(
        "切り札を1つ選べ",
        "SPゲージが満タンになると発動できる。衝撃波で周囲の敵をまとめて叩く。");

    /// <summary>
    /// SPスキル1つ分の説明
    /// </summary>
    public static InfoEntry Describe(SpSkillDefinition def)
    {
        var stats = new List<InfoStat>();
        if (def.Damage > 0f)
        {
            stats.Add(new InfoStat("DMG", $"{def.Damage:0}"));
        }
        float time = Math.Max(Math.Max(def.DebuffDuration, def.BarrierDuration), def.StatusDuration);
        if (time > 0f)
        {
            stats.Add(new InfoStat("TIME", $"{time:0}s"));
        }
        string tag = def.HasBarrier ? "SHIELD"
            : def.Hack ? "HACK"
            : def.Spark ? "SPARK"
            : def.Stun ? "STUN"
            : def.HasDebuff ? "DEBUFF"
            : "BURST";
        return new InfoEntry("SP SKILL", def.Name, tag, def.Description, stats, def.IconPath);
    }

    /// <summary>
    /// 未選択を表すインデックス
    /// </summary>
    public const int NO_SELECTION = -1;

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// SPスキルボタンのトグル
        /// </summary>
        public readonly record struct SpSkillToggled(int Index, bool Pressed);

        /// <summary>
        /// 決定ボタン押下
        /// </summary>
        public readonly record struct ConfirmPressed;

        /// <summary>
        /// ランダムボタン押下
        /// </summary>
        public readonly record struct RandomPressed;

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
        /// 選択肢の表示名
        /// </summary>
        /// <param name="Names">名前</param>
        /// <param name="Icons">アイコン</param>
        /// <param name="Locked">まだ解放していないか</param>
        public readonly record struct Initialized(IReadOnlyList<string> Names, IReadOnlyList<string> Icons, IReadOnlyList<bool> Locked);

        /// <summary>
        /// 選択状態の変化
        /// </summary>
        /// <param name="SelectedIndex">選択中のインデックス（未選択は NO_SELECTION）</param>
        /// <param name="Info">説明パネルの表示内容</param>
        /// <param name="CanConfirm">決定できるか</param>
        public readonly record struct SelectionChanged(int SelectedIndex, IReadOnlyList<InfoEntry> Info, bool CanConfirm);
    }
}

/// <summary>
/// SPスキル選択UI状態定義
/// </summary>
[StateDiagram]
public abstract partial record SelectSpSkillUIState : LogicBlockState
{
    /// <summary>
    /// 選択待ち
    /// </summary>
    public record Idle : SelectSpSkillUIState,
        IGet<SelectSpSkillUILogic.Input.SpSkillToggled>,
        IGet<SelectSpSkillUILogic.Input.ConfirmPressed>,
        IGet<SelectSpSkillUILogic.Input.RandomPressed>,
        IGet<SelectSpSkillUILogic.Input.BackPressed>
    {
        /// <summary>
        /// 選択中のインデックス（OnEnterで初期化する）
        /// </summary>
        private int _selected = SelectSpSkillUILogic.NO_SELECTION;

        /// <summary>
        /// 押された未解放のSPスキル（なければ NO_SELECTION。OnEnterで初期化する）
        /// </summary>
        private int _locked = SelectSpSkillUILogic.NO_SELECTION;

        public Idle()
        {
            this.OnEnter(() =>
            {
                _selected = SelectSpSkillUILogic.NO_SELECTION;
                _locked = SelectSpSkillUILogic.NO_SELECTION;
                Output(new SelectSpSkillUILogic.Output.Initialized(
                    SpSkillCatalog.All.Select(d => d.Name).ToArray(),
                    SpSkillCatalog.All.Select(d => d.IconPath).ToArray(),
                    SpSkillCatalog.All.Select(d => !CanUse(d)).ToArray()));
                NotifySelection();
            });
        }

        public Type On(in SelectSpSkillUILogic.Input.SpSkillToggled input)
        {
            if (input.Index < 0 || input.Index >= SpSkillCatalog.All.Count)
            {
                return ToSelf();
            }
            _locked = SelectSpSkillUILogic.NO_SELECTION;
            if (!CanUse(SpSkillCatalog.All[input.Index]))
            {
                // 未解放のものは選択を変えず、解放のしかたを案内する
                _locked = input.Index;
            }
            else if (input.Pressed)
            {
                // 押されたものだけを選択状態にする（前の選択は外れる）
                _selected = input.Index;
            }
            else if (input.Index == _selected)
            {
                _selected = SelectSpSkillUILogic.NO_SELECTION;
            }
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectSpSkillUILogic.Input.RandomPressed input)
        {
            int[] usable = Enumerable.Range(0, SpSkillCatalog.All.Count).Where(i => CanUse(SpSkillCatalog.All[i])).ToArray();
            _selected = usable[Get<Random>().Next(usable.Length)];
            _locked = SelectSpSkillUILogic.NO_SELECTION;
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectSpSkillUILogic.Input.ConfirmPressed input)
        {
            if (_selected == SelectSpSkillUILogic.NO_SELECTION)
            {
                return ToSelf();
            }
            IGameRepo gameRepo = Get<IGameRepo>();
            gameRepo.SetSelectedSpSkill(SpSkillCatalog.All[_selected].Type);
            gameRepo.NotifySpSkillSelected();
            return ToSelf();
        }

        public Type On(in SelectSpSkillUILogic.Input.BackPressed input)
        {
            Get<IGameRepo>().RequestBack();
            return ToSelf();
        }

        private bool CanUse(SpSkillDefinition def) => Get<IProgressRepo>().CanUse(ProgressCatalog.IdOf(def.Type));

        private void NotifySelection()
        {
            bool selected = _selected != SelectSpSkillUILogic.NO_SELECTION;
            InfoEntry info = _locked != SelectSpSkillUILogic.NO_SELECTION
                ? ProgressText.Locked(ProgressCatalog.IdOf(SpSkillCatalog.All[_locked].Type))
                : selected
                ? SelectSpSkillUILogic.Describe(SpSkillCatalog.All[_selected])
                : SelectSpSkillUILogic.Guide;
            Output(new SelectSpSkillUILogic.Output.SelectionChanged(_selected, new[] { info }, selected));
        }
    }
}
