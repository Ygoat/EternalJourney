namespace EternalJourney.SelectUI.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Utils;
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
        "SPゲージが満タンになると発動できる。攻撃・状態異常・守りから1つだけ持っていける。");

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
        /// タブの押下
        /// </summary>
        public readonly record struct TabPressed(int Tab);

        /// <summary>
        /// ページ送り（1: 次へ / -1: 前へ）
        /// </summary>
        public readonly record struct PageTurned(int Step);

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
        /// 積む武器が決まった（相性の印を付け直す）
        /// </summary>
        public readonly record struct WeaponsChanged;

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
        /// タイルの一覧
        /// </summary>
        public readonly record struct Initialized(TileSheet Sheet);

        /// <summary>
        /// 開いているタブ・ページの変化（選んでいる数もタブに出す）
        /// </summary>
        public readonly record struct TabChanged(TabView View);

        /// <summary>
        /// 積んでいる武器との相性の変化
        /// </summary>
        /// <param name="Marks">SPスキルごとの印（合うものは札、効かないものは暗くする）</param>
        public readonly record struct MarksChanged(IReadOnlyList<TileMark> Marks);

        /// <summary>
        /// 選択状態の変化
        /// </summary>
        /// <param name="Selected">SPスキルごとの選択状態</param>
        /// <param name="Info">説明パネルの表示内容</param>
        /// <param name="CanConfirm">決定できるか</param>
        public readonly record struct SelectionChanged(IReadOnlyList<bool> Selected, IReadOnlyList<InfoEntry> Info, bool CanConfirm);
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
        IGet<SelectSpSkillUILogic.Input.TabPressed>,
        IGet<SelectSpSkillUILogic.Input.PageTurned>,
        IGet<SelectSpSkillUILogic.Input.SpSkillToggled>,
        IGet<SelectSpSkillUILogic.Input.ConfirmPressed>,
        IGet<SelectSpSkillUILogic.Input.RandomPressed>,
        IGet<SelectSpSkillUILogic.Input.BackPressed>,
        IGet<SelectSpSkillUILogic.Input.WeaponsChanged>
    {
        /// <summary>
        /// 選択中のインデックス（OnEnterで初期化する）
        /// </summary>
        private int _selected = SelectSpSkillUILogic.NO_SELECTION;

        /// <summary>
        /// 押された未解放のSPスキル（なければ NO_SELECTION。OnEnterで初期化する）
        /// </summary>
        private int _locked = SelectSpSkillUILogic.NO_SELECTION;

        /// <summary>
        /// タブとタイル（解放の状態を写すので、OnEnterで作り直す）
        /// </summary>
        private TileSheet _sheet = default!;

        /// <summary>
        /// 開いているタブとページ（OnEnterで初期化する）
        /// </summary>
        private TilePlace _place;

        public Idle()
        {
            this.OnEnter(() => Get<IGameRepo>().WeaponSelected += OnWeaponSelected);
            this.OnEnter(() =>
            {
                _selected = Get<IGameRepo>().Draft is Loadout draft
                    ? SpSkillCatalog.All.IndexWhere(sp => sp.Type == draft.SpSkill && CanUse(sp))
                    : SelectSpSkillUILogic.NO_SELECTION;
                _locked = SelectSpSkillUILogic.NO_SELECTION;
                _sheet = TileSheet.Create(
                    SpSkillCatalog.All, Enum.GetValues<SpSkillGroup>(), sp => sp.Group, SpSkillCatalog.GroupName,
                    sp => new TileView(sp.Name, sp.IconPath, Locked: !CanUse(sp), Tone: sp.Tone));
                _place = _selected == SelectSpSkillUILogic.NO_SELECTION ? default : _sheet.PlaceOf(_selected);
                Output(new SelectSpSkillUILogic.Output.Initialized(_sheet));
                NotifyMarks();
                NotifySelection();
            });
            this.OnExit(() => Get<IGameRepo>().WeaponSelected -= OnWeaponSelected);
        }

        private void OnWeaponSelected() => Input(new SelectSpSkillUILogic.Input.WeaponsChanged());

        /// <summary>
        /// 武器を選び直したら、相性の印と説明を付け直す（選んだSPスキルは残す）
        /// </summary>
        public Type On(in SelectSpSkillUILogic.Input.WeaponsChanged input)
        {
            NotifyMarks();
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectSpSkillUILogic.Input.TabPressed input)
        {
            _place = new TilePlace(input.Tab);
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectSpSkillUILogic.Input.PageTurned input)
        {
            _place = _sheet.Turn(_place, input.Step);
            NotifySelection();
            return ToSelf();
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
            int[] usable = Enumerable.Range(0, SpSkillCatalog.All.Count).Where(i => CanUse(SpSkillCatalog.All[i]) && FitOf(i) != Fit.Weak).ToArray();
            _selected = usable[Get<Random>().Next(usable.Length)];
            _place = _sheet.PlaceOf(_selected);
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

        private Fit FitOf(int index) => LoadoutFit.Of(SpSkillCatalog.All[index], Get<IGameRepo>().SelectedWeapons);

        /// <summary>
        /// 相性の印（まだ解放していないものには付けない）
        /// </summary>
        private void NotifyMarks() => Output(new SelectSpSkillUILogic.Output.MarksChanged(
            SpSkillCatalog.All.Select((sp, i) => CanUse(sp) ? TileMark.Of(FitOf(i)) : default).ToArray()));

        private void NotifySelection()
        {
            bool selected = _selected != SelectSpSkillUILogic.NO_SELECTION;
            InfoEntry info = _locked != SelectSpSkillUILogic.NO_SELECTION
                ? ProgressText.Locked(ProgressCatalog.IdOf(SpSkillCatalog.All[_locked].Type))
                : selected
                ? EquipmentInfo.SpSkill(SpSkillCatalog.All[_selected], FitOf(_selected))
                : SelectSpSkillUILogic.Guide;
            Output(new SelectSpSkillUILogic.Output.TabChanged(_sheet.Show(_place, i => i == _selected ? 1 : 0)));
            Output(new SelectSpSkillUILogic.Output.SelectionChanged(
                Enumerable.Range(0, SpSkillCatalog.All.Count).Select(i => i == _selected).ToArray(), new[] { info }, selected));
        }
    }
}
