namespace EternalJourney.Briefing.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Utils;

/// <summary>
/// 出撃前の装備一覧のロジックインターフェース
/// </summary>
public interface IBriefingLogic : ILogicBlock;

/// <summary>
/// 出撃前の画面のロジック。ビルドを選び、中身を確かめてから出撃する
/// </summary>
[Meta]
public partial class BriefingLogic : LogicBlock, IBriefingLogic
{
    /// <summary>
    /// 開いたときに説明を出しておく項目（船）
    /// </summary>
    public const int FIRST_ITEM = 1;

    public BriefingLogic()
    {
        // ステートを事前確保
        Set(new BriefingState.Closed());
        Set(new BriefingState.Choosing());
        Set(new BriefingState.Open());
    }

    /// <summary>
    /// 選んでいるビルドがない
    /// </summary>
    public const int NO_SELECTION = -1;

    /// <summary>
    /// 選べるビルド。先頭が前回のビルドで、その後ろに格納庫で保存した枠が続く
    /// </summary>
    public static IReadOnlyList<(string Name, Loadout? Build)> Choices(ISaveRepo saveRepo) =>
        saveRepo.Builds.Select((build, slot) => (BuildInfo.NameOf(slot), build)).Prepend((BuildInfo.LAST_NAME, saveRepo.Loadout)).ToArray();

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
        /// ビルドを選んだ
        /// </summary>
        public readonly record struct BuildSelected(int Index);

        /// <summary>
        /// 選んだビルドの中身を見る
        /// </summary>
        public readonly record struct BuildConfirmed;

        /// <summary>
        /// 項目にかざした・押した
        /// </summary>
        public readonly record struct ItemSelected(int Index);

        /// <summary>
        /// スタートボタンを押した
        /// </summary>
        public readonly record struct StartPressed;

        /// <summary>
        /// 戻るボタンを押した
        /// </summary>
        public readonly record struct BackPressed;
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
        /// ビルドを選ぶ画面と、中身を見る画面のどちらを出すか
        /// </summary>
        public readonly record struct PageChanged(bool Choosing);

        /// <summary>
        /// 選べるビルドが変わった
        /// </summary>
        public readonly record struct BuildsChanged(IReadOnlyList<BuildSlotView> Builds);

        /// <summary>
        /// 選んでいるビルドが変わった
        /// </summary>
        /// <param name="Selected">番号（なければ NO_SELECTION）</param>
        /// <param name="Info">ビルドの説明</param>
        /// <param name="CanConfirm">中身を見に進めるか</param>
        public readonly record struct BuildSelectionChanged(int Selected, InfoEntry Info, bool CanConfirm);

        /// <summary>
        /// 並べる装備が変わった
        /// </summary>
        /// <param name="Name">ビルドの名前</param>
        /// <param name="Items">装備</param>
        /// <param name="Synergies">積んだ武器で起こせる掛け合わせの札</param>
        public readonly record struct ItemsChanged(string Name, IReadOnlyList<EquipmentSlot> Items, IReadOnlyList<TileMark> Synergies);

        /// <summary>
        /// 説明を出している項目が変わった
        /// </summary>
        public readonly record struct SelectionChanged(int Selected, InfoEntry Info);
    }
}

/// <summary>
/// 出撃前の装備一覧の状態定義
/// </summary>
[StateDiagram]
public abstract partial record BriefingState : LogicBlockState
{
    /// <summary>
    /// 閉じている
    /// </summary>
    public record Closed : BriefingState, IGet<BriefingLogic.Input.Requested>
    {
        public Closed()
        {
            this.OnEnter(() =>
            {
                Get<IAppRepo>().BriefingRequested += OnRequested;
                Output(new BriefingLogic.Output.VisibilityChanged(false));
            });
            this.OnExit(() =>
            {
                Output(new BriefingLogic.Output.VisibilityChanged(true));
                Get<IAppRepo>().BriefingRequested -= OnRequested;
            });
        }

        private void OnRequested() => Input(new BriefingLogic.Input.Requested());

        public Type On(in BriefingLogic.Input.Requested input)
        {
            Get<Choosing>().Selected = null;
            return To<Choosing>();
        }
    }

    /// <summary>
    /// ビルドを選んでいる
    /// </summary>
    public record Choosing : BriefingState,
        IGet<BriefingLogic.Input.BuildSelected>,
        IGet<BriefingLogic.Input.BuildConfirmed>,
        IGet<BriefingLogic.Input.BackPressed>
    {
        /// <summary>
        /// 選んでいる番号（null なら、使えるもののうち先頭を選ぶ。遷移の前に決める）
        /// </summary>
        public int? Selected { get; set; }

        private IReadOnlyList<(string Name, Loadout? Build)> _choices = Array.Empty<(string, Loadout?)>();

        public Choosing()
        {
            this.OnEnter(() =>
            {
                _choices = BriefingLogic.Choices(Get<ISaveRepo>());
                Output(new BriefingLogic.Output.PageChanged(true));
                Output(new BriefingLogic.Output.BuildsChanged(
                    _choices.Select(choice => BuildInfo.View(choice.Name, choice.Build)).ToArray()));
                Select(Selected ?? _choices.IndexWhere(choice => choice.Build is not null));
            });
        }

        private void Select(int index)
        {
            Selected = index;
            Loadout? build = index == BriefingLogic.NO_SELECTION ? null : _choices[index].Build;
            Output(new BriefingLogic.Output.BuildSelectionChanged(
                index,
                build is null
                    ? InfoEntry.Guide("ビルドがない", "一度出撃するか、格納庫の「ビルド」で組むと、ここから選んですぐに出撃できる。")
                    : BuildInfo.Describe(_choices[index].Name, build),
                build is not null));
        }

        public Type On(in BriefingLogic.Input.BuildSelected input)
        {
            // 空の枠は選べない（今の選択を示し直す）
            Select(_choices[input.Index].Build is null ? Selected!.Value : input.Index);
            return ToSelf();
        }

        public Type On(in BriefingLogic.Input.BuildConfirmed input)
        {
            if (Selected is not int index || index == BriefingLogic.NO_SELECTION)
            {
                return ToSelf();
            }
            (Get<Open>().Name, Get<Open>().Build) = (_choices[index].Name, _choices[index].Build!);
            return To<Open>();
        }

        public Type On(in BriefingLogic.Input.BackPressed input) => To<Closed>();
    }

    /// <summary>
    /// 選んだビルドの中身を見ている
    /// </summary>
    public record Open : BriefingState,
        IGet<BriefingLogic.Input.ItemSelected>,
        IGet<BriefingLogic.Input.StartPressed>,
        IGet<BriefingLogic.Input.BackPressed>
    {
        /// <summary>
        /// 並べている装備（OnEnter で作り直す）
        /// </summary>
        private IReadOnlyList<EquipmentSlot> _items = Array.Empty<EquipmentSlot>();

        private int _selected;

        /// <summary>
        /// 選んだビルドとその名前（遷移の前に決める）
        /// </summary>
        public Loadout Build { get; set; } = new();

        public string Name { get; set; } = "";

        public Open()
        {
            this.OnEnter(() =>
            {
                // 開いていないステージを指すビルドは、出撃するときと同じく最初のステージに直す
                if (!Get<IProgressRepo>().CanEnter(Build.Stage))
                {
                    Build = Build with { Stage = StageId.Asteroid };
                }
                _items = EquipmentInfo.Slots(Build, Get<IProgressRepo>().Progress.Value);
                Output(new BriefingLogic.Output.PageChanged(false));
                Output(new BriefingLogic.Output.ItemsChanged(Name, _items, TileMark.ReactionTags(Build.Weapons)));
                Select(BriefingLogic.FIRST_ITEM);
            });
        }

        private void Select(int index)
        {
            _selected = index;
            Output(new BriefingLogic.Output.SelectionChanged(index, _items[index].Info));
        }

        public Type On(in BriefingLogic.Input.ItemSelected input)
        {
            // かざした後に押したときなど、同じ項目なら説明を出し直さない
            if (input.Index != _selected)
            {
                Select(input.Index);
            }
            return ToSelf();
        }

        /// <summary>
        /// 選んだビルドで出撃する（次からはこれが前回のビルドになる）
        /// </summary>
        public Type On(in BriefingLogic.Input.StartPressed input)
        {
            Get<ISaveRepo>().SetLoadout(Build);
            Get<IAppRepo>().RequestLaunch(GameEntry.LastLoadout);
            return To<Closed>();
        }

        /// <summary>
        /// ビルドを選び直す（選んだ所に戻る）
        /// </summary>
        public Type On(in BriefingLogic.Input.BackPressed input) => To<Choosing>();
    }
}
