namespace EternalJourney.ResultUI;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.BuildPicker;
using EternalJourney.Cores.Models.Navigators;
using EternalJourney.Game.Domain;
using EternalJourney.Navigator;
using EternalJourney.ResultUI.State;
using Godot;

/// <summary>
/// リザルトUIインターフェース
/// </summary>
public interface IResultUI : IControl
{
}

/// <summary>
/// リザルトUIクラス
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class ResultUI : Control, IResultUI
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    /// <summary>
    /// リザルトUIロジック
    /// </summary>
    public IResultUILogic ResultUILogic { get; set; } = default!;

    /// <summary>
    /// リザルトUIバインド
    /// </summary>
    public LogicBlock.Binding ResultUIBinding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// スコアラベル
    /// </summary>
    [Node]
    public ILabel ScoreLabel { get; set; } = default!;

    /// <summary>
    /// タイマーラベル
    /// </summary>
    [Node]
    public ILabel TimerLabel { get; set; } = default!;

    /// <summary>
    /// 撃破数などのラベル
    /// </summary>
    [Node]
    public ILabel DetailLabel { get; set; } = default!;

    /// <summary>
    /// 与ダメージの内訳の枠
    /// </summary>
    [Node]
    public IPanelContainer DamagePanel { get; set; } = default!;

    /// <summary>
    /// 与ダメージの内訳
    /// </summary>
    [Node]
    public IDamageList DamageList { get; set; } = default!;

    /// <summary>
    /// 掛け合わせのまとめ
    /// </summary>
    [Node]
    public ILabel SynergyLabel { get; set; } = default!;

    /// <summary>
    /// 自己ベストのラベル
    /// </summary>
    [Node]
    public ILabel BestLabel { get; set; } = default!;

    /// <summary>
    /// 自己ベスト更新のラベル
    /// </summary>
    [Node]
    public ILabel NewRecordLabel { get; set; } = default!;

    /// <summary>
    /// 持ち帰ったコアのラベル
    /// </summary>
    [Node]
    public ILabel CoresLabel { get; set; } = default!;

    /// <summary>
    /// 新しいステージが開いた知らせ
    /// </summary>
    [Node]
    public ILabel StageLabel { get; set; } = default!;

    /// <summary>
    /// 実績を達成した知らせ
    /// </summary>
    [Node]
    public ILabel AchievedLabel { get; set; } = default!;

    /// <summary>
    /// 格納庫を開くボタン
    /// </summary>
    [Node]
    public IButton HangarButton { get; set; } = default!;

    /// <summary>
    /// 自動の再出撃までの秒読み
    /// </summary>
    [Node]
    public ILabel CountdownLabel { get; set; } = default!;

    /// <summary>
    /// 同じ構成で再出撃するボタン
    /// </summary>
    [Node]
    public IButton RetryButton { get; set; } = default!;

    /// <summary>
    /// 構成を選び直すボタン
    /// </summary>
    [Node]
    public IButton LoadoutButton { get; set; } = default!;

    /// <summary>
    /// 今の構成をビルドとして保存するボタン
    /// </summary>
    [Node]
    public IButton SaveBuildButton { get; set; } = default!;

    /// <summary>
    /// 自動クイック強化の切り替え
    /// </summary>
    [Node]
    public ICheckButton AutoUpgradeToggle { get; set; } = default!;

    [Node]
    public IButton QuickUpgradeButton { get; set; } = default!;

    [Node]
    public IQuickUpgradePanel QuickUpgradePanel { get; set; } = default!;

    /// <summary>
    /// 指揮官用AIの案内を置く場所
    /// </summary>
    [Node]
    public IControl NavigatorSlot { get; set; } = default!;

    [Node]
    public INavigatorGuide NavigatorGuide { get; set; } = default!;

    /// <summary>
    /// 保存先の枠を選ぶ画面
    /// </summary>
    [Node]
    public IBuildPicker BuildPicker { get; set; } = default!;

    /// <summary>
    /// タイトルへ戻るボタン
    /// </summary>
    [Node]
    public IButton TitleButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    /// <summary>
    /// アプリケーションリポジトリ
    /// </summary>
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    /// <summary>
    /// ゲームリポジトリ
    /// </summary>
    [Dependency]
    public IGameRepo GameRepo => this.DependOn<IGameRepo>();

    /// <summary>
    /// セーブデータリポジトリ
    /// </summary>
    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());

    /// <summary>
    /// 進み具合リポジトリ
    /// </summary>
    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    public void Setup()
    {
        ResultUILogic = new ResultUILogic();
        ResultUIBinding = ResultUILogic.Bind();
        SetProcess(false);
    }

    public void OnResolved()
    {
        ResultUILogic.Set(AppRepo);
        ResultUILogic.Set(GameRepo);
        ResultUILogic.Set(SaveRepo);
        ResultUILogic.Set(ProgressRepo);
        ResultUIBinding
            .OnOutput((in ResultUILogic.Output.UpdateDisplay o) =>
            {
                ScoreLabel.Text = o.Score;
                TimerLabel.Text = o.Time;
                DetailLabel.Text = o.Detail;
                BestLabel.Text = o.Best;
                NewRecordLabel.Visible = o.NewRecord;
            })
            .OnOutput((in ResultUILogic.Output.DamageShown o) =>
            {
                DamagePanel.Visible = o.Rows.Count > 0;
                DamageList.SetRows(o.Rows);
                SynergyLabel.Text = o.Synergy;
            })
            .OnOutput((in ResultUILogic.Output.StageOpened o) =>
            {
                StageLabel.Text = o.Text;
                StageLabel.Visible = o.Text.Length > 0;
            })
            .OnOutput((in ResultUILogic.Output.Achieved o) =>
            {
                AchievedLabel.Text = o.Text;
                AchievedLabel.Visible = o.Text.Length > 0;
            })
            .OnOutput((in ResultUILogic.Output.CoresChanged o) =>
            {
                CoresLabel.Text = o.Text;
                HangarButton.Visible = o.CanOpenHangar;
            })
            .OnOutput((in ResultUILogic.Output.SaveChanged o) =>
            {
                SaveBuildButton.Text = o.Text;
                SaveBuildButton.Visible = o.CanSave;
            })
            .OnOutput((in ResultUILogic.Output.SlotsShown o) =>
            {
                BuildPicker.Visible = o.Visible;
                BuildPicker.ShowSlots(o.Slots);
            })
            .OnOutput((in ResultUILogic.Output.SlotChanged o) => BuildPicker.ShowSelection(o.Slot, o.Info, o.ActionText, true))
            .OnOutput((in ResultUILogic.Output.UpgradeInvited o) =>
            {
                NavigatorSlot.Visible = o.Guidance is not null;
                QuickUpgradeButton.Visible = o.Guidance is not null;
                QuickUpgradeButton.Disabled = !o.CanUpgrade;
                if (o.Guidance is NavigatorGuidance guidance)
                {
                    NavigatorGuide.Guide(guidance);
                }
            })
            .OnOutput((in ResultUILogic.Output.AutoUpgradeShown o) =>
            {
                AutoUpgradeToggle.SetPressedNoSignal(o.Enabled);
                AutoUpgradeToggle.Text = o.Text;
                AutoUpgradeToggle.Visible = o.Visible;
            })
            .OnOutput((in ResultUILogic.Output.UpgradeShown o) => QuickUpgradePanel.ShowUpgrade(o.View))
            .OnOutput((in ResultUILogic.Output.CountdownChanged o) =>
            {
                CountdownLabel.Text = o.Text;
                QuickUpgradePanel.ShowCountdown(o.Text);
            });
        RetryButton.Pressed += OnRetryPressed;
        LoadoutButton.Pressed += OnLoadoutPressed;
        TitleButton.Pressed += OnTitlePressed;
        HangarButton.Pressed += OnHangarPressed;
        SaveBuildButton.Pressed += OnSavePressed;
        QuickUpgradeButton.Pressed += OnUpgradePressed;
        AutoUpgradeToggle.Toggled += OnAutoUpgradeToggled;
        QuickUpgradePanel.Confirmed += OnUpgradeConfirmed;
        QuickUpgradePanel.Cancelled += OnUpgradeCancelled;
        BuildPicker.SlotPressed += OnSlotSelected;
        BuildPicker.ActionPressed += OnSaveConfirmed;
        BuildPicker.BackPressed += OnSaveCancelled;
        ResultUILogic.Start<ResultUIState.Waiting>();
        SetProcess(true);
    }

    public void OnProcess(double delta) => ResultUILogic.Input(new ResultUILogic.Input.Tick((float)delta));

    private void OnRetryPressed() => ResultUILogic.Input(new ResultUILogic.Input.RetryPressed());

    private void OnLoadoutPressed() => ResultUILogic.Input(new ResultUILogic.Input.LoadoutPressed());

    private void OnTitlePressed() => ResultUILogic.Input(new ResultUILogic.Input.TitlePressed());

    private void OnHangarPressed() => ResultUILogic.Input(new ResultUILogic.Input.HangarPressed());

    private void OnSavePressed() => ResultUILogic.Input(new ResultUILogic.Input.SavePressed());

    private void OnUpgradePressed() => ResultUILogic.Input(new ResultUILogic.Input.UpgradePressed());

    private void OnAutoUpgradeToggled(bool enabled) =>
        ResultUILogic.Input(new ResultUILogic.Input.AutoUpgradeToggled(enabled));

    private void OnUpgradeConfirmed() => ResultUILogic.Input(new ResultUILogic.Input.UpgradeConfirmed());

    private void OnUpgradeCancelled() => ResultUILogic.Input(new ResultUILogic.Input.UpgradeCancelled());

    private void OnSlotSelected(int slot) => ResultUILogic.Input(new ResultUILogic.Input.SlotSelected(slot));

    private void OnSaveConfirmed() => ResultUILogic.Input(new ResultUILogic.Input.SaveConfirmed());

    private void OnSaveCancelled() => ResultUILogic.Input(new ResultUILogic.Input.SaveCancelled());

    public void OnExitTree()
    {
        RetryButton.Pressed -= OnRetryPressed;
        LoadoutButton.Pressed -= OnLoadoutPressed;
        TitleButton.Pressed -= OnTitlePressed;
        HangarButton.Pressed -= OnHangarPressed;
        SaveBuildButton.Pressed -= OnSavePressed;
        QuickUpgradeButton.Pressed -= OnUpgradePressed;
        AutoUpgradeToggle.Toggled -= OnAutoUpgradeToggled;
        QuickUpgradePanel.Confirmed -= OnUpgradeConfirmed;
        QuickUpgradePanel.Cancelled -= OnUpgradeCancelled;
        BuildPicker.SlotPressed -= OnSlotSelected;
        BuildPicker.ActionPressed -= OnSaveConfirmed;
        BuildPicker.BackPressed -= OnSaveCancelled;
        ResultUIBinding.Dispose();
        ((System.IDisposable)ResultUILogic).Dispose();
    }
}
