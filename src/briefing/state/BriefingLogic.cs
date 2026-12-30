namespace EternalJourney.Briefing.State;

using System;
using System.Collections.Generic;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ui;

/// <summary>
/// 出撃前の装備一覧のロジックインターフェース
/// </summary>
public interface IBriefingLogic : ILogicBlock;

/// <summary>
/// 出撃前の装備一覧（前回の構成を並べ、スタートで出撃する）のロジック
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
        Set(new BriefingState.Open());
    }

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
        /// 項目にかざした・押した
        /// </summary>
        public readonly record struct ItemSelected(int Index);

        /// <summary>
        /// スタートボタンを押した
        /// </summary>
        public readonly record struct StartPressed;

        /// <summary>
        /// 編成し直すボタンを押した
        /// </summary>
        public readonly record struct ChangePressed;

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
        /// 並べる装備が変わった
        /// </summary>
        /// <param name="Items">装備</param>
        /// <param name="Synergies">積んだ武器で成立した相乗効果の札</param>
        public readonly record struct ItemsChanged(IReadOnlyList<EquipmentSlot> Items, IReadOnlyList<TileMark> Synergies);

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

        // まだ一度も出撃していなければ、並べるものがない
        public Type On(in BriefingLogic.Input.Requested input) =>
            Get<ISaveRepo>().Loadout is null ? ToSelf() : To<Open>();
    }

    /// <summary>
    /// 開いている
    /// </summary>
    public record Open : BriefingState,
        IGet<BriefingLogic.Input.ItemSelected>,
        IGet<BriefingLogic.Input.StartPressed>,
        IGet<BriefingLogic.Input.ChangePressed>,
        IGet<BriefingLogic.Input.BackPressed>
    {
        /// <summary>
        /// 並べている装備（OnEnter で作り直す）
        /// </summary>
        private IReadOnlyList<EquipmentSlot> _items = Array.Empty<EquipmentSlot>();

        private int _selected;

        public Open()
        {
            this.OnEnter(() =>
            {
                Loadout loadout = Get<ISaveRepo>().Loadout!;
                _items = EquipmentInfo.Slots(loadout, Get<IProgressRepo>().Progress.Value);
                Output(new BriefingLogic.Output.ItemsChanged(_items, TileMark.SynergyTags(loadout.Weapons)));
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

        public Type On(in BriefingLogic.Input.StartPressed input)
        {
            Get<IAppRepo>().RequestLaunch(GameEntry.LastLoadout);
            return To<Closed>();
        }

        /// <summary>
        /// 選択画面から、構成を選び直して出撃する
        /// </summary>
        public Type On(in BriefingLogic.Input.ChangePressed input)
        {
            Get<IAppRepo>().RequestLaunch(GameEntry.SelectLoadout);
            return To<Closed>();
        }

        public Type On(in BriefingLogic.Input.BackPressed input) => To<Closed>();
    }
}
