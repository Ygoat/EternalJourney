namespace EternalJourney.SelectUI.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Utils;
using EternalJourney.Game.Domain;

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
        /// <param name="Marks">スキルごとの印（合うものは札、効かないものは暗くする）</param>
        public readonly record struct MarksChanged(IReadOnlyList<TileMark> Marks);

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
        IGet<SelectSkillUILogic.Input.TabPressed>,
        IGet<SelectSkillUILogic.Input.PageTurned>,
        IGet<SelectSkillUILogic.Input.SkillToggled>,
        IGet<SelectSkillUILogic.Input.RandomPressed>,
        IGet<SelectSkillUILogic.Input.SelectButtonPressed>,
        IGet<SelectSkillUILogic.Input.BackPressed>,
        IGet<SelectSkillUILogic.Input.WeaponsChanged>
    {
        private static readonly TileSheet _sheet = TileSheet.Create(
            SkillCatalog.All, Enum.GetValues<SkillGroup>(), skill => skill.Group, SkillCatalog.GroupName,
            skill => new TileView(skill.Name, skill.IconPath, Tone: skill.Tone));

        // 選択状態（選んだ順）と開いているタブ・ページ。OnEnterで初期化する
        private TilePlace _place;
        private readonly List<int> _selected = new();
        private IReadOnlyList<InfoEntry> _info = new[] { SelectSkillUILogic.Guide };

        public Idle()
        {
            this.OnEnter(() => Get<IGameRepo>().WeaponSelected += OnWeaponSelected);
            this.OnEnter(() =>
            {
                _selected.Clear();
                if (Get<IGameRepo>().Draft is Loadout draft)
                {
                    _selected.AddRange(draft.Skills.Take(SelectSkillUILogic.MAX_SKILLS)
                        .Select(type => SkillCatalog.All.IndexWhere(skill => skill.Type == type)));
                }
                _place = _selected.Count > 0 ? _sheet.PlaceOf(_selected[0]) : default;
                _info = new[] { SelectSkillUILogic.Guide };
                Output(new SelectSkillUILogic.Output.Initialized(_sheet));
                NotifyMarks();
                NotifySelection();
            });
            this.OnExit(() => Get<IGameRepo>().WeaponSelected -= OnWeaponSelected);
        }

        private void OnWeaponSelected() => Input(new SelectSkillUILogic.Input.WeaponsChanged());

        /// <summary>
        /// 武器を選び直したら、相性の印と説明を付け直す（選んだスキルは残す）
        /// </summary>
        public Type On(in SelectSkillUILogic.Input.WeaponsChanged input)
        {
            if (_selected.Count > 0)
            {
                _info = new[] { Entry(_selected[^1], _selected.Count, compact: false) };
            }
            NotifyMarks();
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectSkillUILogic.Input.TabPressed input)
        {
            _place = new TilePlace(input.Tab);
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectSkillUILogic.Input.PageTurned input)
        {
            _place = _sheet.Turn(_place, input.Step);
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectSkillUILogic.Input.SkillToggled input)
        {
            if (input.Index < 0 || input.Index >= SkillCatalog.All.Count)
            {
                return ToSelf();
            }
            if (input.Pressed && !_selected.Contains(input.Index) && _selected.Count < SelectSkillUILogic.MAX_SKILLS)
            {
                _selected.Add(input.Index);
                _info = new[] { Entry(input.Index, _selected.Count, compact: false) };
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
            // 積んだ武器に効かないスキルは引かない
            int[] usable = Enumerable.Range(0, SkillCatalog.All.Count).Where(i => FitOf(i) != Fit.Weak).ToArray();
            _selected.AddRange(RandomPick.Distinct(Get<Random>(), usable.Length, SelectSkillUILogic.MAX_SKILLS).Select(i => usable[i]));
            _info = _selected.Select((index, order) => Entry(index, order + 1, compact: true)).ToArray();
            _place = _sheet.PlaceOf(_selected[0]);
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
            gameRepo.SetSelectedSkills(_selected.Select(i => SkillCatalog.All[i].Type).ToList());
            gameRepo.NotifySkillSelected();
            return ToSelf();
        }

        public Type On(in SelectSkillUILogic.Input.BackPressed input)
        {
            Get<IGameRepo>().RequestBack();
            return ToSelf();
        }

        private Fit FitOf(int index) => LoadoutFit.Of(SkillCatalog.All[index], Get<IGameRepo>().SelectedWeapons);

        private InfoEntry Entry(int index, int order, bool compact) => EquipmentInfo.Skill(
            SkillCatalog.All[index].Type, $"SKILL {order}/{SelectSkillUILogic.MAX_SKILLS}", compact, FitOf(index));

        private TileMark[] Marks() => Enumerable.Range(0, SkillCatalog.All.Count).Select(i => TileMark.Of(FitOf(i))).ToArray();

        private void NotifyMarks() => Output(new SelectSkillUILogic.Output.MarksChanged(Marks()));

        private void NotifySelection()
        {
            bool[] selected = Enumerable.Range(0, SkillCatalog.All.Count).Select(_selected.Contains).ToArray();
            Output(new SelectSkillUILogic.Output.TabChanged(_sheet.Show(_place, i => _selected.Contains(i) ? 1 : 0)));
            Output(new SelectSkillUILogic.Output.SelectionChanged(selected, _info, _selected.Count > 0));
        }
    }
}
