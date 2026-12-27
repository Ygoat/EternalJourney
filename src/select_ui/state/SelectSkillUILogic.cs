namespace EternalJourney.SelectUI.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Utils;
using EternalJourney.Game.Domain;
using EternalJourney.Skills;

/// <summary>
/// スキル選択UIロジックインターフェース
/// </summary>
public interface ISelectSkillUILogic : ILogicBlock;

/// <summary>
/// スキル選択UIロジック（最大4つまで選ぶ）
/// </summary>
[Meta]
public partial class SelectSkillUILogic : LogicBlock, ISelectSkillUILogic
{
    public SelectSkillUILogic()
    {
        // ステートを事前確保
        Set(new SelectSkillUIState.Idle());
    }

    /// <summary>
    /// 選べるスキルの最大数
    /// </summary>
    public const int MAX_SKILLS = 4;

    /// <summary>
    /// 何も選んでいないときの案内
    /// </summary>
    public static readonly InfoEntry Guide = InfoEntry.Guide(
        "スキルを装備せよ",
        $"最大{MAX_SKILLS}つまで選択可能。バトル中はクールタイムが明けるたびに発動できる。");

    /// <summary>
    /// スキル1つ分の説明（compact のときは本文を省く）
    /// </summary>
    public static InfoEntry Describe(SkillType skill, string caption, bool compact) =>
        new(caption,
            SkillInfo.GetName(skill),
            SkillInfo.GetTag(skill),
            compact ? "" : SkillInfo.GetDescription(skill),
            new[] { new InfoStat("CT", $"{SkillInfo.GetCooldown(skill):0}s") },
            SkillInfo.GetIcon(skill));

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// スキルトグル
        /// </summary>
        public readonly record struct SkillToggled(int Index, bool Pressed);

        /// <summary>
        /// ランダムボタン押下
        /// </summary>
        public readonly record struct RandomPressed;

        /// <summary>
        /// 選択ボタン押下
        /// </summary>
        public readonly record struct SelectButtonPressed;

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
        /// スキルの表示名
        /// </summary>
        public readonly record struct Initialized(IReadOnlyList<string> Names, IReadOnlyList<string> Icons);

        /// <summary>
        /// 選択状態の変化
        /// </summary>
        /// <param name="Selected">スキルごとの選択状態</param>
        /// <param name="Info">説明パネルの表示内容</param>
        /// <param name="CanConfirm">決定できるか（1つ以上選んでいる）</param>
        public readonly record struct SelectionChanged(IReadOnlyList<bool> Selected, IReadOnlyList<InfoEntry> Info, bool CanConfirm);
    }
}

/// <summary>
/// スキル選択UI状態定義
/// </summary>
[StateDiagram]
public abstract partial record SelectSkillUIState : LogicBlockState
{
    /// <summary>
    /// 待機
    /// </summary>
    public record Idle : SelectSkillUIState,
        IGet<SelectSkillUILogic.Input.SkillToggled>,
        IGet<SelectSkillUILogic.Input.RandomPressed>,
        IGet<SelectSkillUILogic.Input.SelectButtonPressed>,
        IGet<SelectSkillUILogic.Input.BackPressed>
    {
        // 選択状態（選んだ順。OnEnterで初期化する）
        private readonly List<int> _selected = new();
        private IReadOnlyList<InfoEntry> _info = new[] { SelectSkillUILogic.Guide };

        public Idle()
        {
            this.OnEnter(() =>
            {
                _selected.Clear();
                _info = new[] { SelectSkillUILogic.Guide };
                Output(new SelectSkillUILogic.Output.Initialized(
                    SkillRegistry.SelectableSkills.Select(SkillInfo.GetName).ToArray(),
                    SkillRegistry.SelectableSkills.Select(SkillInfo.GetIcon).ToArray()));
                NotifySelection();
            });
        }

        public Type On(in SelectSkillUILogic.Input.SkillToggled input)
        {
            if (input.Index < 0 || input.Index >= SkillRegistry.SelectableSkills.Length)
            {
                return ToSelf();
            }
            if (input.Pressed && !_selected.Contains(input.Index) && _selected.Count < SelectSkillUILogic.MAX_SKILLS)
            {
                _selected.Add(input.Index);
                SkillType skill = SkillRegistry.SelectableSkills[input.Index];
                _info = new[] { SelectSkillUILogic.Describe(skill, $"SKILL {_selected.Count}/{SelectSkillUILogic.MAX_SKILLS}", compact: false) };
            }
            else if (!input.Pressed)
            {
                _selected.Remove(input.Index);
                if (_selected.Count == 0)
                {
                    _info = new[] { SelectSkillUILogic.Guide };
                }
            }
            // 5つ目は選択状態に戻さない（NotifySelection で押下が解除される）
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectSkillUILogic.Input.RandomPressed input)
        {
            _selected.Clear();
            _selected.AddRange(RandomPick.Distinct(Get<Random>(), SkillRegistry.SelectableSkills.Length, SelectSkillUILogic.MAX_SKILLS));
            _info = _selected
                .Select((index, order) => SelectSkillUILogic.Describe(
                    SkillRegistry.SelectableSkills[index], $"SKILL {order + 1}/{SelectSkillUILogic.MAX_SKILLS}", compact: true))
                .ToArray();
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectSkillUILogic.Input.SelectButtonPressed input)
        {
            if (_selected.Count == 0)
            {
                return ToSelf();
            }
            IGameRepo gameRepo = Get<IGameRepo>();
            gameRepo.SetSelectedSkills(_selected.Select(i => SkillRegistry.SelectableSkills[i]).ToList());
            gameRepo.NotifySkillSelected();
            return ToSelf();
        }

        public Type On(in SelectSkillUILogic.Input.BackPressed input)
        {
            Get<IGameRepo>().RequestBack();
            return ToSelf();
        }

        private void NotifySelection()
        {
            bool[] selected = Enumerable.Range(0, SkillRegistry.SelectableSkills.Length).Select(_selected.Contains).ToArray();
            Output(new SelectSkillUILogic.Output.SelectionChanged(selected, _info, _selected.Count > 0));
        }
    }
}
