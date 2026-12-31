namespace EternalJourney.SelectUI.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Utils;
using EternalJourney.Game.Domain;

/// <summary>
/// 武器選択UIロジックインターフェース
/// </summary>
public interface ISelectWeaponUILogic : ILogicBlock;

/// <summary>
/// 武器選択UIロジック。
/// 武器を選ぶと空いている銃座に左上→右上→左下→右下の順でセットする。
/// 銃座を選んでから武器を選ぶと、その銃座にセットする（選択中の銃座をもう一度押すと外す）
/// </summary>
[Meta]
public partial class SelectWeaponUILogic : LogicBlock, ISelectWeaponUILogic
{
    public SelectWeaponUILogic()
    {
        // ステートを事前確保
        Set(new SelectWeaponUIState.Idle());
    }

    /// <summary>
    /// 武器が入っていない銃座
    /// </summary>
    public const int EMPTY = -1;

    /// <summary>
    /// タイルの1行に入る文字数
    /// </summary>
    public const int TILE_NAME_CHARS = 7;

    /// <summary>
    /// 銃座を選んでいない
    /// </summary>
    public const int NO_SLOT = -1;

    /// <summary>
    /// 空の銃座の表示
    /// </summary>
    public const string EMPTY_LABEL = "EMPTY";

    /// <summary>
    /// 武器を順にセットする銃座の順番（左上 → 右上 → 左下 → 右下）
    /// </summary>
    public static readonly IReadOnlyList<int> FillOrder = new[] { 0, 2, 1, 3 };

    /// <summary>
    /// 何も選んでいないときの案内
    /// </summary>
    public static readonly InfoEntry Guide = InfoEntry.Guide(
        "武器を装備せよ",
        "武器を選ぶと左上→右上→左下→右下の順に入る。銃座を選んでから武器を選ぶと付け替えられる。");

    /// <summary>
    /// 銃座1つ分の表示
    /// </summary>
    /// <param name="Label">ボタンの文字（武器名。場所は船の絵の四隅に置いて示す）</param>
    /// <param name="IconPath">武器のアイコン（空なら出さない）</param>
    /// <param name="StatusPath">武器が与える状態異常のアイコン（空なら出さない）</param>
    public readonly record struct SlotView(string Label, string IconPath, string StatusPath);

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
        /// 武器ボタン押下
        /// </summary>
        public readonly record struct WeaponPressed(int Index);

        /// <summary>
        /// 銃座ボタン押下
        /// </summary>
        public readonly record struct SlotPressed(int Slot);

        /// <summary>
        /// ランダムボタン押下
        /// </summary>
        public readonly record struct RandomPressed;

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
        /// 武器の一覧
        /// </summary>
        /// <param name="Sheet">武器のタブとタイル</param>
        /// <param name="ShipIcon">乗っている船の絵</param>
        public readonly record struct Initialized(TileSheet Sheet, string ShipIcon);

        /// <summary>
        /// 開いているタブ・ページの変化（選んでいる数もタブに出す）
        /// </summary>
        public readonly record struct TabChanged(TabView View);

        /// <summary>
        /// 掛け合わせの表示の変化
        /// </summary>
        /// <param name="Marks">武器ごとの印（積んだ武器と掛け合わせを起こす武器に★を付ける）</param>
        /// <param name="Synergies">積んだ武器で起こせる掛け合わせの札</param>
        /// <param name="Hint">札が1つもないときの案内（あれば空）</param>
        public readonly record struct SynergyChanged(IReadOnlyList<TileMark> Marks, IReadOnlyList<SynergyTag> Synergies, string Hint);

        /// <summary>
        /// 選択状態の変化
        /// </summary>
        /// <param name="Equipped">武器ごとに、どこかの銃座にセットされているか</param>
        /// <param name="SlotNames">武器ごとの、装備している銃座の名前（装備していなければ空）</param>
        /// <param name="Slots">銃座ごとの表示（銃座 0〜3 の順）</param>
        /// <param name="ActiveSlot">選択中の銃座（なければ NO_SLOT）</param>
        /// <param name="Info">説明パネルの表示内容</param>
        /// <param name="CanConfirm">すべての銃座が埋まっているか</param>
        public readonly record struct SelectionChanged(
            IReadOnlyList<bool> Equipped,
            IReadOnlyList<IReadOnlyList<string>> SlotNames,
            IReadOnlyList<SlotView> Slots,
            int ActiveSlot,
            IReadOnlyList<InfoEntry> Info,
            bool CanConfirm);
    }

    /// <summary>
    /// 銃座のボタン表示
    /// </summary>
    public static SlotView ToSlotView(int weapon) => weapon == EMPTY
        ? new SlotView(EMPTY_LABEL, "", "")
        : new SlotView(WeaponCatalog.All[weapon].Name, WeaponCatalog.All[weapon].IconPath, StatusPathOf(WeaponCatalog.All[weapon]));

    /// <summary>
    /// 武器が与える状態異常のアイコン（なければ空）
    /// </summary>
    public static string StatusPathOf(WeaponDefinition weapon) =>
        weapon.Element is StatusElement element ? StatusElements.IconPathOf(element) : "";

    /// <summary>
    /// 装備している銃座の名前（左上 → 右上 → 左下 → 右下の順。装備していなければ空）
    /// </summary>
    /// <param name="slots">銃座ごとの武器（銃座 0〜3 の順）</param>
    /// <param name="weapon">武器</param>
    public static IReadOnlyList<string> SlotNamesOf(IReadOnlyList<int> slots, int weapon) =>
        FillOrder.Where(slot => slots[slot] == weapon).Select(WeaponCatalog.SlotName).ToArray();
}

/// <summary>
/// 武器選択UI状態定義
/// </summary>
[StateDiagram]
public abstract partial record SelectWeaponUIState : LogicBlockState
{
    /// <summary>
    /// 選択待ち
    /// </summary>
    public record Idle : SelectWeaponUIState,
        IGet<SelectWeaponUILogic.Input.TabPressed>,
        IGet<SelectWeaponUILogic.Input.PageTurned>,
        IGet<SelectWeaponUILogic.Input.WeaponPressed>,
        IGet<SelectWeaponUILogic.Input.SlotPressed>,
        IGet<SelectWeaponUILogic.Input.RandomPressed>,
        IGet<SelectWeaponUILogic.Input.ConfirmPressed>,
        IGet<SelectWeaponUILogic.Input.BackPressed>
    {
        // 選択状態（OnEnterで初期化する）
        private readonly int[] _slots = new int[WeaponCatalog.SLOT_COUNT];
        private int _active = SelectWeaponUILogic.NO_SLOT;
        private IReadOnlyList<InfoEntry> _info = new[] { SelectWeaponUILogic.Guide };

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
                Loadout? draft = Get<IGameRepo>().Draft;
                for (int slot = 0; slot < _slots.Length; slot++)
                {
                    _slots[slot] = draft is null
                        ? SelectWeaponUILogic.EMPTY
                        : WeaponCatalog.All.IndexWhere(weapon => weapon.Type == draft.Weapons[slot] && CanUse(weapon));
                }
                _active = SelectWeaponUILogic.NO_SLOT;
                _info = new[] { SelectWeaponUILogic.Guide };
                _place = default;
                _sheet = TileSheet.Create(
                    WeaponCatalog.All, WeaponCatalog.Kinds, weapon => weapon.Kind, WeaponCatalog.KindName,
                    weapon => new TileView(TileSheet.BreakName(weapon.Name, SelectWeaponUILogic.TILE_NAME_CHARS), weapon.IconPath, Locked: !CanUse(weapon),
                        BadgePath: SelectWeaponUILogic.StatusPathOf(weapon)));
                Output(new SelectWeaponUILogic.Output.Initialized(_sheet, Get<IProgressRepo>().Ship.IconPath));
                NotifySelection();
            });
        }

        public Type On(in SelectWeaponUILogic.Input.TabPressed input)
        {
            _place = new TilePlace(input.Tab);
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectWeaponUILogic.Input.PageTurned input)
        {
            _place = _sheet.Turn(_place, input.Step);
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectWeaponUILogic.Input.WeaponPressed input)
        {
            if (input.Index < 0 || input.Index >= WeaponCatalog.All.Count)
            {
                return ToSelf();
            }
            WeaponDefinition def = WeaponCatalog.All[input.Index];
            if (!CanUse(def))
            {
                _info = new[] { ProgressText.Locked(ProgressCatalog.IdOf(def.Type)) };
                NotifySelection();
                return ToSelf();
            }
            int slot = _active != SelectWeaponUILogic.NO_SLOT
                ? _active
                : SelectWeaponUILogic.FillOrder.FirstOrDefault(s => _slots[s] == SelectWeaponUILogic.EMPTY, SelectWeaponUILogic.NO_SLOT);
            if (slot == SelectWeaponUILogic.NO_SLOT)
            {
                // 空きがなければセットせず、付け替え方を案内する
                _info = new[] { Describe(def, "銃座を選択") };
            }
            else
            {
                _slots[slot] = input.Index;
                _active = SelectWeaponUILogic.NO_SLOT;
                _info = new[] { Describe(def, $"SET / {WeaponCatalog.SlotName(slot)}") };
            }
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectWeaponUILogic.Input.SlotPressed input)
        {
            if (input.Slot < 0 || input.Slot >= _slots.Length)
            {
                return ToSelf();
            }
            string slotName = WeaponCatalog.SlotName(input.Slot);
            if (_active == input.Slot)
            {
                // 選択中の銃座をもう一度押すと外す
                _slots[input.Slot] = SelectWeaponUILogic.EMPTY;
                _active = SelectWeaponUILogic.NO_SLOT;
                _info = new[] { InfoEntry.Guide($"{slotName}を外した", "武器を選ぶと空いている銃座にセットされる。") };
            }
            else
            {
                _active = input.Slot;
                int weapon = _slots[input.Slot];
                // 付け替える相手を探しやすいよう、いま入っている武器のタブを開く
                _place = weapon == SelectWeaponUILogic.EMPTY ? _place : _sheet.PlaceOf(weapon);
                _info = new[]
                {
                    weapon == SelectWeaponUILogic.EMPTY
                        ? InfoEntry.Guide($"{slotName}を選択中", "武器を選ぶとこの銃座にセットされる。もう一度押すと外す。")
                        : Describe(WeaponCatalog.All[weapon], $"SLOT / {slotName}"),
                };
            }
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectWeaponUILogic.Input.RandomPressed input)
        {
            Random rng = Get<Random>();
            int[] usable = Enumerable.Range(0, WeaponCatalog.All.Count).Where(i => CanUse(WeaponCatalog.All[i])).ToArray();
            for (int slot = 0; slot < _slots.Length; slot++)
            {
                _slots[slot] = usable[rng.Next(usable.Length)];
            }
            _active = SelectWeaponUILogic.NO_SLOT;
            _info = SelectWeaponUILogic.FillOrder
                .Select(slot => Describe(
                    WeaponCatalog.All[_slots[slot]], $"SLOT / {WeaponCatalog.SlotName(slot)}"))
                .ToArray();
            NotifySelection();
            return ToSelf();
        }

        public Type On(in SelectWeaponUILogic.Input.ConfirmPressed input)
        {
            if (!CanConfirm)
            {
                return ToSelf();
            }
            IGameRepo gameRepo = Get<IGameRepo>();
            gameRepo.SetSelectedWeapons(_slots.Select(i => WeaponCatalog.All[i].Type).ToArray());
            gameRepo.NotifyWeaponSelected();
            return ToSelf();
        }

        public Type On(in SelectWeaponUILogic.Input.BackPressed input)
        {
            Get<IGameRepo>().RequestBack();
            return ToSelf();
        }

        private bool CanUse(WeaponDefinition def) => Get<IProgressRepo>().CanUse(ProgressCatalog.IdOf(def.Type));

        /// <summary>
        /// 今の強化レベルでの武器の性能
        /// </summary>
        private InfoEntry Describe(WeaponDefinition def, string caption) =>
            EquipmentInfo.Weapon(def, caption, Get<IProgressRepo>().Progress.Value.LevelOf(ProgressCatalog.IdOf(def.Type)));

        private bool CanConfirm => _slots.All(i => i != SelectWeaponUILogic.EMPTY);

        private void NotifySelection()
        {
            bool[] equipped = Enumerable.Range(0, WeaponCatalog.All.Count).Select(i => _slots.Contains(i)).ToArray();
            IReadOnlyList<string>[] slotNames = equipped.Select((_, i) => SelectWeaponUILogic.SlotNamesOf(_slots, i)).ToArray();
            SelectWeaponUILogic.SlotView[] slots = _slots.Select(SelectWeaponUILogic.ToSlotView).ToArray();
            WeaponType[] mounted = _slots.Where(i => i != SelectWeaponUILogic.EMPTY).Select(i => WeaponCatalog.All[i].Type).ToArray();
            TileMark[] marks = WeaponCatalog.All.Select(weapon => CanUse(weapon) ? TileMark.OfPartner(mounted, weapon) : default).ToArray();
            // タブには、これから装備できる相手がいるときだけ印を付ける
            TileMark[] candidates = marks.Select((mark, i) => equipped[i] ? default : mark).ToArray();
            Output(new SelectWeaponUILogic.Output.TabChanged(_sheet.Show(_place, i => _slots.Count(weapon => weapon == i), candidates)));
            IReadOnlyList<SynergyTag> synergies = SynergyTag.ListOf(mounted);
            Output(new SelectWeaponUILogic.Output.SynergyChanged(marks, synergies, synergies.Count == 0 ? SynergyTag.HINT : ""));
            Output(new SelectWeaponUILogic.Output.SelectionChanged(equipped, slotNames, slots, _active, _info, CanConfirm));
        }
    }
}
