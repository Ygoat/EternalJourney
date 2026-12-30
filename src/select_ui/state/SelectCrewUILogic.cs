namespace EternalJourney.SelectUI.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Utils;
using EternalJourney.Game.Domain;

/// <summary>
/// クルー選択UIロジックインターフェース
/// </summary>
public interface ISelectCrewUILogic : ILogicBlock;

/// <summary>
/// クルー選択UIロジック（指揮官1名・作業クルー4名を選ぶ）
/// </summary>
[Meta]
public partial class SelectCrewUILogic : LogicBlock, ISelectCrewUILogic
{
    public SelectCrewUILogic()
    {
        // ステートを事前確保
        Set(new SelectCrewUIState.Idle());
    }

    /// <summary>
    /// 何も選んでいないときの案内
    /// </summary>
    public static readonly InfoEntry Guide = InfoEntry.Guide(
        "クルーを編成せよ",
        $"指揮官1名と作業クルー{CrewCatalog.WORKER_COUNT}名を選ぶ。作業クルーは銃座につき、武器の操作と修復を担う。");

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
        /// クルーのボタンのトグル
        /// </summary>
        /// <param name="Index">候補の番号（Candidates の順）</param>
        /// <param name="Pressed">押したあとの状態</param>
        public readonly record struct CrewToggled(int Index, bool Pressed);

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
        /// 候補の一覧
        /// </summary>
        public readonly record struct Initialized(TileSheet Sheet);

        /// <summary>
        /// 開いているタブ・ページの変化（選んだ人数もタブに出す）
        /// </summary>
        public readonly record struct TabChanged(TabView View);

        /// <summary>
        /// 選択状態の変化
        /// </summary>
        /// <param name="Selected">候補ごとの選択状態</param>
        /// <param name="Info">説明パネルの表示内容</param>
        /// <param name="CanConfirm">決定できるか</param>
        public readonly record struct SelectionChanged(IReadOnlyList<bool> Selected, IReadOnlyList<InfoEntry> Info, bool CanConfirm);
    }

    /// <summary>
    /// 候補（指揮官 → 作業クルーの順）
    /// </summary>
    public static readonly IReadOnlyList<CrewDefinition> Candidates = CrewCatalog.Commanders.Concat(CrewCatalog.Workers).ToArray();

    /// <summary>
    /// タブに並べる役割
    /// </summary>
    public static readonly IReadOnlyList<CrewRole> Roles = new[] { CrewRole.Commander, CrewRole.Worker };

    /// <summary>
    /// タブの名前
    /// </summary>
    public static string RoleName(CrewRole role) => role == CrewRole.Commander ? "指揮官" : "作業クルー";

    /// <summary>
    /// 役割ごとに乗せる人数
    /// </summary>
    public static int SeatsOf(CrewRole role) => role == CrewRole.Commander ? 1 : CrewCatalog.WORKER_COUNT;

    /// <summary>
    /// 候補の表示名（名前と個性）
    /// </summary>
    public static string ButtonLabel(CrewDefinition crew) =>
        $"{crew.Name}\n{CrewCatalog.PersonalityName(crew.Personality)}";
}

/// <summary>
/// クルー選択UI状態定義
/// </summary>
[StateDiagram]
public abstract partial record SelectCrewUIState : LogicBlockState
{
    /// <summary>
    /// 選択待ち
    /// </summary>
    public record Idle : SelectCrewUIState,
        IGet<SelectCrewUILogic.Input.TabPressed>,
        IGet<SelectCrewUILogic.Input.PageTurned>,
        IGet<SelectCrewUILogic.Input.CrewToggled>,
        IGet<SelectCrewUILogic.Input.ConfirmPressed>,
        IGet<SelectCrewUILogic.Input.RandomPressed>,
        IGet<SelectCrewUILogic.Input.BackPressed>
    {
        /// <summary>
        /// 選んだ候補（選んだ順。OnEnterで初期化する）
        /// </summary>
        private readonly List<int> _selected = new();

        /// <summary>
        /// 押された未解放のクルー（なければ null）
        /// </summary>
        private CrewDefinition? _locked;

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
            this.OnEnter(() =>
            {
                _selected.Clear();
                if (Get<IGameRepo>().Draft is Loadout draft)
                {
                    _selected.AddRange(draft.WorkerIds.Append(draft.CommanderId)
                        .Select(id => SelectCrewUILogic.Candidates.IndexWhere(crew => crew.Id == id && CanUse(crew)))
                        .Where(index => index >= 0));
                }
                _locked = null;
                _place = default;
                _sheet = TileSheet.Create(
                    SelectCrewUILogic.Candidates, SelectCrewUILogic.Roles, crew => crew.Role, SelectCrewUILogic.RoleName,
                    crew => new TileView(SelectCrewUILogic.ButtonLabel(crew), crew.IconPath, Locked: !CanUse(crew)));
                Output(new SelectCrewUILogic.Output.Initialized(_sheet));
                NotifySelection();
            });
        }

        public Type On(in SelectCrewUILogic.Input.TabPressed input)
        {
            _place = new TilePlace(input.Tab);
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectCrewUILogic.Input.PageTurned input)
        {
            _place = _sheet.Turn(_place, input.Step);
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectCrewUILogic.Input.CrewToggled input)
        {
            if (input.Index < 0 || input.Index >= SelectCrewUILogic.Candidates.Count)
            {
                return ToSelf();
            }
            CrewDefinition crew = SelectCrewUILogic.Candidates[input.Index];
            // 未解放のクルーは選択を変えず、解放のしかたを案内する
            _locked = CanUse(crew) ? null : crew;
            if (_locked is null)
            {
                if (!input.Pressed)
                {
                    _selected.Remove(input.Index);
                }
                else if (!_selected.Contains(input.Index))
                {
                    Board(crew, input.Index);
                }
            }
            // 5人目の作業クルーは選択状態に戻さない（NotifySelection で押下が解除される）
            NotifySelection();
            return ToSelf();
        }

        /// <summary>
        /// 空きがあれば乗せる。指揮官は1名だけなので、前の指揮官と入れ替える
        /// </summary>
        private void Board(CrewDefinition crew, int index)
        {
            if (crew.Role == CrewRole.Commander)
            {
                _selected.RemoveAll(i => SelectCrewUILogic.Candidates[i].Role == CrewRole.Commander);
            }
            if (CountOf(crew.Role) < SelectCrewUILogic.SeatsOf(crew.Role))
            {
                _selected.Add(index);
            }
        }

        public Type On(in SelectCrewUILogic.Input.RandomPressed input)
        {
            Random rng = Get<Random>();
            _locked = null;
            _selected.Clear();
            foreach (CrewRole role in SelectCrewUILogic.Roles)
            {
                int[] usable = Enumerable.Range(0, SelectCrewUILogic.Candidates.Count)
                    .Where(i => SelectCrewUILogic.Candidates[i].Role == role && CanUse(SelectCrewUILogic.Candidates[i])).ToArray();
                _selected.AddRange(RandomPick.Distinct(rng, usable.Length, SelectCrewUILogic.SeatsOf(role)).Select(i => usable[i]));
            }
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectCrewUILogic.Input.ConfirmPressed input)
        {
            if (!CanConfirm)
            {
                return ToSelf();
            }
            CrewDefinition[] crews = _selected.Select(i => SelectCrewUILogic.Candidates[i]).ToArray();
            IGameRepo gameRepo = Get<IGameRepo>();
            gameRepo.SetSelectedCrew(
                crews.Single(crew => crew.Role == CrewRole.Commander),
                crews.Where(crew => crew.Role == CrewRole.Worker).ToArray());
            gameRepo.NotifyCrewSelected();
            return ToSelf();
        }

        public Type On(in SelectCrewUILogic.Input.BackPressed input)
        {
            Get<IGameRepo>().RequestBack();
            return ToSelf();
        }

        private bool CanUse(CrewDefinition crew) => Get<IProgressRepo>().CanUse(ProgressCatalog.IdOfCrew(crew.Id));

        private int CountOf(CrewRole role) => _selected.Count(i => SelectCrewUILogic.Candidates[i].Role == role);

        private bool CanConfirm => SelectCrewUILogic.Roles.All(role => CountOf(role) == SelectCrewUILogic.SeatsOf(role));

        /// <summary>
        /// 選んだクルーの説明（最後に選んだ1人をいちばん上に出す）。誰も選んでいなければ案内
        /// </summary>
        private InfoEntry[] BuildInfo()
        {
            if (_locked is CrewDefinition locked)
            {
                return new[] { ProgressText.Locked(ProgressCatalog.IdOfCrew(locked.Id)) };
            }
            IProgressRepo progressRepo = Get<IProgressRepo>();
            return _selected.Count == 0
                ? new[] { SelectCrewUILogic.Guide }
                : Enumerable.Reverse(_selected).Select(i => EquipmentInfo.Crew(progressRepo.Trained(SelectCrewUILogic.Candidates[i]))).ToArray();
        }

        private void NotifySelection()
        {
            bool[] selected = Enumerable.Range(0, SelectCrewUILogic.Candidates.Count).Select(_selected.Contains).ToArray();
            string[] labels = SelectCrewUILogic.Roles
                .Select(role => $"{SelectCrewUILogic.RoleName(role)} {CountOf(role)}/{SelectCrewUILogic.SeatsOf(role)}").ToArray();
            Output(new SelectCrewUILogic.Output.TabChanged(_sheet.Show(_place, _ => 0) with { Labels = labels }));
            Output(new SelectCrewUILogic.Output.SelectionChanged(selected, BuildInfo(), CanConfirm));
        }
    }
}
