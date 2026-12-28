namespace EternalJourney.Hangar.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Ui;

/// <summary>
/// 格納庫のタブ
/// </summary>
public enum HangarTab
{
    Ship,
    Weapon,
    Crew,

    /// <summary>
    /// まだ持っていないもの
    /// </summary>
    Unlock,
}

/// <summary>
/// 格納庫ロジックインターフェース
/// </summary>
public interface IHangarLogic : ILogicBlock;

/// <summary>
/// 格納庫ロジック。持ち帰ったコアで船・武器・クルーを強化し、新しいものを解放する
/// </summary>
[Meta]
public partial class HangarLogic : LogicBlock, IHangarLogic
{
    public HangarLogic()
    {
        // ステートを事前確保
        Set(new HangarState.Closed());
        Set(new HangarState.Open());
    }

    /// <summary>
    /// 選んでいるものがない
    /// </summary>
    public const int NO_SELECTION = -1;

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 開く
        /// </summary>
        public readonly record struct Requested;

        /// <summary>
        /// タブを選んだ
        /// </summary>
        public readonly record struct TabPressed(HangarTab Tab);

        /// <summary>
        /// 項目を選んだ
        /// </summary>
        public readonly record struct ItemPressed(int Index);

        /// <summary>
        /// 解放・強化・乗り換えのボタンを押した
        /// </summary>
        public readonly record struct ActionPressed;

        /// <summary>
        /// 閉じるボタンを押した
        /// </summary>
        public readonly record struct ClosePressed;
    }

    /// <summary>
    /// 項目1つ分の表示
    /// </summary>
    /// <param name="Label">名前とレベル（または値段）</param>
    /// <param name="IconPath">アイコン</param>
    /// <param name="Locked">まだ解放していない</param>
    /// <param name="Large">絵の大きい項目（船）。小さいタイルとは別の段に並べる</param>
    public readonly record struct ItemView(string Label, string IconPath, bool Locked, bool Large);

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 画面を出す／隠す
        /// </summary>
        public readonly record struct VisibilityChanged(bool Visible);

        /// <summary>
        /// 持っているコア
        /// </summary>
        public readonly record struct CoresChanged(string Text);

        /// <summary>
        /// 項目の一覧（タブの切り替え・購入で変わる）
        /// </summary>
        public readonly record struct ItemsChanged(HangarTab Tab, IReadOnlyList<ItemView> Items);

        /// <summary>
        /// 選んでいる項目
        /// </summary>
        /// <param name="Selected">番号（なければ NO_SELECTION）</param>
        /// <param name="Info">説明</param>
        /// <param name="ActionText">ボタンの文字</param>
        /// <param name="CanAct">ボタンを押せるか</param>
        public readonly record struct SelectionChanged(int Selected, InfoEntry Info, string ActionText, bool CanAct);

        /// <summary>
        /// 解放・強化・乗り換えができた（演出用）
        /// </summary>
        public readonly record struct Succeeded(int Index);
    }

    /// <summary>
    /// タブに並べる項目
    /// </summary>
    public static IReadOnlyList<ProgressItem> ItemsOf(HangarTab tab) => tab switch
    {
        HangarTab.Ship => ProgressCatalog.All.Where(item => item.Kind is ProgressKind.Ship or ProgressKind.ShipUpgrade).ToArray(),
        HangarTab.Weapon => ProgressCatalog.All.Where(item => item.Kind == ProgressKind.Weapon).ToArray(),
        HangarTab.Crew => ProgressCatalog.All.Where(item => item.Kind == ProgressKind.Crew).ToArray(),
        // 安い順に並べ、次の目標が見つけやすいようにする
        _ => ProgressCatalog.All.Where(item => item.UnlockPrice > 0).OrderBy(item => item.UnlockPrice).ToArray(),
    };

    /// <summary>
    /// 一覧のタイルの表示
    /// </summary>
    public static ItemView ToView(ProgressItem item, ProgressData data, HangarTab tab)
    {
        bool large = item.Kind == ProgressKind.Ship;
        if (!data.IsUnlocked(item.Id))
        {
            return new ItemView($"{item.Name}\n{ProgressText.Cores(item.UnlockPrice)}", item.IconPath, true, large);
        }
        string state = tab == HangarTab.Unlock ? "解放済み"
            : item.Kind == ProgressKind.Ship ? data.Ship == ShipOf(item) ? "搭乗中" : "所有"
            : LevelText(item, data);
        return new ItemView($"{item.Name}\n{state}", item.IconPath, false, large);
    }

    /// <summary>
    /// 選んだ項目の説明
    /// </summary>
    public static InfoEntry Describe(ProgressItem item, ProgressData data)
    {
        if (!data.IsUnlocked(item.Id))
        {
            return new InfoEntry("LOCKED / 未解放", item.Name, item.Trait, item.Description, Array.Empty<InfoStat>(), item.IconPath);
        }
        if (item.Upgrade is not UpgradeTrack track)
        {
            return new InfoEntry(item.Kind == ProgressKind.Ship ? "SHIP" : "解放済み", item.Name, item.Trait, item.Description, Array.Empty<InfoStat>(), item.IconPath);
        }
        int level = data.LevelOf(item.Id);
        string now = level > 0 || item.Kind == ProgressKind.Crew ? track.Effect(level) : "強化なし";
        string next = level < track.MaxLevel ? $"\n次: {track.Effect(level + 1)}" : "";
        return new InfoEntry(LevelText(item, data), item.Name, item.Trait, $"{item.Description}\n今: {now}{next}", Array.Empty<InfoStat>(), item.IconPath);
    }

    /// <summary>
    /// ボタンの文字と、押せるか
    /// </summary>
    public static (string Text, bool CanAct) ActionOf(ProgressItem item, ProgressData data)
    {
        if (data.PriceOf(item.Id) is int price)
        {
            string verb = data.IsUnlocked(item.Id) ? "強化" : "解放";
            return data.CanBuy(item.Id)
                ? ($"{verb}する  {ProgressText.Cores(price)}", true)
                : ($"{verb} {ProgressText.Cores(price)}（あと {ProgressText.Cores(price - data.Cores)}）", false);
        }
        if (item.Kind == ProgressKind.Ship)
        {
            return data.Ship == ShipOf(item) ? ("搭乗中", false) : ("乗り換える", true);
        }
        return (item.Upgrade is null ? "解放済み" : "最大まで強化済み", false);
    }

    /// <summary>
    /// 船の項目が指す船の種類
    /// </summary>
    public static ShipType ShipOf(ProgressItem item) =>
        ShipCatalog.All.First(ship => ProgressCatalog.IdOf(ship.Type) == item.Id).Type;

    private static string LevelText(ProgressItem item, ProgressData data)
    {
        int level = data.LevelOf(item.Id);
        return level >= (item.Upgrade?.MaxLevel ?? 0) ? "LV MAX" : $"LV {level}";
    }
}

/// <summary>
/// 格納庫の状態定義
/// </summary>
[StateDiagram]
public abstract partial record HangarState : LogicBlockState
{
    /// <summary>
    /// 閉じている
    /// </summary>
    public record Closed : HangarState, IGet<HangarLogic.Input.Requested>
    {
        public Closed()
        {
            this.OnEnter(() => Get<IAppRepo>().HangarRequested += OnRequested);
            this.OnEnter(() => Output(new HangarLogic.Output.VisibilityChanged(false)));
            this.OnExit(() => Get<IAppRepo>().HangarRequested -= OnRequested);
        }

        private void OnRequested() => Input(new HangarLogic.Input.Requested());

        public Type On(in HangarLogic.Input.Requested input) => To<Open>();
    }

    /// <summary>
    /// 開いている
    /// </summary>
    public record Open : HangarState,
        IGet<HangarLogic.Input.TabPressed>,
        IGet<HangarLogic.Input.ItemPressed>,
        IGet<HangarLogic.Input.ActionPressed>,
        IGet<HangarLogic.Input.ClosePressed>
    {
        // 表示の状態（OnEnterで初期化する）
        private HangarTab _tab;
        private int _selected = HangarLogic.NO_SELECTION;
        private IReadOnlyList<ProgressItem> _items = Array.Empty<ProgressItem>();
        private AutoValue<ProgressData>.Binding? _progressBinding;

        public Open()
        {
            this.OnEnter(() =>
            {
                ShowTab(HangarTab.Ship);
                // 登録した時点で今の値が届くので、ここで最初の表示も済む
                _progressBinding = Get<IProgressRepo>().Progress.Bind();
                _progressBinding.OnValue(_ => Refresh());
                Output(new HangarLogic.Output.VisibilityChanged(true));
            });
            this.OnExit(() =>
            {
                _progressBinding?.Dispose();
                _progressBinding = null;
            });
        }

        private ProgressData Data => Get<IProgressRepo>().Progress.Value;

        public Type On(in HangarLogic.Input.TabPressed input)
        {
            ShowTab(input.Tab);
            Refresh();
            return ToSelf();
        }

        public Type On(in HangarLogic.Input.ItemPressed input)
        {
            if (input.Index >= 0 && input.Index < _items.Count)
            {
                _selected = input.Index;
                NotifySelection();
            }
            return ToSelf();
        }

        public Type On(in HangarLogic.Input.ActionPressed input)
        {
            if (_selected == HangarLogic.NO_SELECTION)
            {
                return ToSelf();
            }
            ProgressItem item = _items[_selected];
            IProgressRepo repo = Get<IProgressRepo>();
            if (repo.TryBuy(item.Id))
            {
                Output(new HangarLogic.Output.Succeeded(_selected));
            }
            else if (item.Kind == ProgressKind.Ship && Data.IsUnlocked(item.Id) && Data.Ship != HangarLogic.ShipOf(item))
            {
                repo.SelectShip(HangarLogic.ShipOf(item));
                Output(new HangarLogic.Output.Succeeded(_selected));
            }
            return ToSelf();
        }

        public Type On(in HangarLogic.Input.ClosePressed input)
        {
            Get<IAppRepo>().NotifyHangarClosed();
            return To<Closed>();
        }

        private void ShowTab(HangarTab tab)
        {
            _tab = tab;
            _items = HangarLogic.ItemsOf(tab);
            _selected = HangarLogic.NO_SELECTION;
        }

        private void Refresh()
        {
            ProgressData data = Data;
            Output(new HangarLogic.Output.CoresChanged(ProgressText.Cores(data.Cores)));
            Output(new HangarLogic.Output.ItemsChanged(
                _tab, _items.Select(item => HangarLogic.ToView(item, data, _tab)).ToArray()));
            NotifySelection();
        }

        private void NotifySelection()
        {
            if (_selected == HangarLogic.NO_SELECTION)
            {
                Output(new HangarLogic.Output.SelectionChanged(_selected, GuideOf(_tab), "項目を選択", false));
                return;
            }
            ProgressItem item = _items[_selected];
            (string text, bool canAct) = HangarLogic.ActionOf(item, Data);
            Output(new HangarLogic.Output.SelectionChanged(_selected, HangarLogic.Describe(item, Data), text, canAct));
        }

        private static InfoEntry GuideOf(HangarTab tab) => tab switch
        {
            HangarTab.Ship => InfoEntry.Guide("船を改造する", "強化はずっと残り、次の出撃から効く。船を買うと乗り換えられる。"),
            HangarTab.Weapon => InfoEntry.Guide("武器を鍛える", "武器の種類ごとに威力を上げる。同じ武器を何門積んでも、すべてに効く。"),
            HangarTab.Crew => InfoEntry.Guide("クルーを訓練する", "訓練すると、そのクルーの得意な効果が伸びる。"),
            _ => InfoEntry.Guide("新しい装備を手に入れる", "撃破・ボス・到達レベルに応じて持ち帰ったコアで解放する。"),
        };
    }
}
