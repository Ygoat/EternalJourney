namespace EternalJourney.ResultUI.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Navigators;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.Cores.Utils;
using EternalJourney.Game.Domain;

/// <summary>
/// リザルトUIロジックインターフェース
/// </summary>
public interface IResultUILogic : ILogicBlock;

/// <summary>
/// リザルトUIロジック。結果と自己ベストを出し、Auto モードか自動クイック強化なら、数秒後に同じ構成で再出撃する
/// </summary>
[Meta]
public partial class ResultUILogic : LogicBlock, IResultUILogic
{
    /// <summary>
    /// 自動で次の出撃まで待つ時間（秒）
    /// </summary>
    public const float AUTO_REDEPLOY_DELAY = 10f;

    /// <summary>
    /// 自動で強化した内容を見せておく時間（秒）
    /// </summary>
    public const float AUTO_UPGRADED_TIME = 3f;

    public ResultUILogic()
    {
        // ステートを事前確保
        Set(new ResultUIState.Waiting());
        Set(new ResultUIState.Showing());
        Set(new ResultUIState.InHangar());
        Set(new ResultUIState.SavingBuild());
        Set(new ResultUIState.Upgrading());
        Set(new ResultUIState.AutoUpgraded());
        Set(new ResultUIState.Leaving());
    }

    /// <summary>
    /// 与ダメージの内訳に出す行の数（残りは1行にまとめる）
    /// </summary>
    public const int DAMAGE_ROWS = 5;

    /// <summary>
    /// まとめた行の名前
    /// </summary>
    public const string OTHERS = "その他";

    /// <summary>
    /// 与ダメージの内訳の1行
    /// </summary>
    /// <param name="Name">武器などの名前</param>
    /// <param name="IconPath">絵（ないものは空）</param>
    /// <param name="Ratio">棒の長さ（一番多いものを 1 とする）</param>
    /// <param name="Share">全体に占める割合の表示</param>
    /// <param name="Best">一番働いた武器か</param>
    public readonly record struct DamageRow(string Name, string IconPath, float Ratio, string Share, bool Best);

    /// <summary>
    /// クイック強化の1行
    /// </summary>
    /// <param name="Name">強化するものの名前</param>
    /// <param name="IconPath">絵</param>
    /// <param name="Level">レベルの変化</param>
    /// <param name="Effect">効果の変化</param>
    public readonly record struct UpgradeRow(string Name, string IconPath, string Level, string Effect);

    /// <summary>
    /// クイック強化のウィンドウの表示内容
    /// </summary>
    /// <param name="Title">見出し</param>
    /// <param name="Cost">使うコアと残り</param>
    /// <param name="Rows">強化前と強化後の差分</param>
    /// <param name="Confirming">強化するか聞いている（false なら、もう強化した知らせ）</param>
    public sealed record UpgradeView(string Title, string Cost, IReadOnlyList<UpgradeRow> Rows, bool Confirming);

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 結果を出す
        /// </summary>
        public readonly record struct Shown;

        /// <summary>
        /// 時間経過
        /// </summary>
        public readonly record struct Tick(float Delta);

        /// <summary>
        /// 同じ構成で再出撃する
        /// </summary>
        public readonly record struct RetryPressed;

        /// <summary>
        /// 構成を選び直す
        /// </summary>
        public readonly record struct LoadoutPressed;

        /// <summary>
        /// タイトルへ戻る
        /// </summary>
        public readonly record struct TitlePressed;

        /// <summary>
        /// 格納庫を開く
        /// </summary>
        public readonly record struct HangarPressed;

        /// <summary>
        /// 格納庫が閉じた
        /// </summary>
        public readonly record struct HangarClosed;

        /// <summary>
        /// 今の構成をビルドとして保存する枠を選ぶ
        /// </summary>
        public readonly record struct SavePressed;

        /// <summary>
        /// 保存先の枠を選んだ
        /// </summary>
        public readonly record struct SlotSelected(int Slot);

        /// <summary>
        /// 選んだ枠に保存する
        /// </summary>
        public readonly record struct SaveConfirmed;

        /// <summary>
        /// 保存せずに戻る
        /// </summary>
        public readonly record struct SaveCancelled;

        /// <summary>
        /// クイック強化のウィンドウを開く
        /// </summary>
        public readonly record struct UpgradePressed;

        /// <summary>
        /// 表示した内容で強化する
        /// </summary>
        public readonly record struct UpgradeConfirmed;

        /// <summary>
        /// 強化せずに戻る
        /// </summary>
        public readonly record struct UpgradeCancelled;

        /// <summary>
        /// 自動クイック強化を切り替えた
        /// </summary>
        public readonly record struct AutoUpgradeToggled(bool Enabled);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 表示内容更新
        /// </summary>
        /// <param name="Score">スコアの表示</param>
        /// <param name="Time">時間の表示</param>
        /// <param name="Detail">撃破数などの表示</param>
        /// <param name="Best">自己ベストの表示</param>
        /// <param name="NewRecord">自己ベストを更新した</param>
        public readonly record struct UpdateDisplay(string Score, string Time, string Detail, string Best, bool NewRecord);

        /// <summary>
        /// 持ち帰ったコアの表示
        /// </summary>
        /// <param name="Text">増えた数と持っている数（デバッグモードでは空）</param>
        /// <param name="CanOpenHangar">格納庫を開けるか（デバッグモードでは開けない）</param>
        public readonly record struct CoresChanged(string Text, bool CanOpenHangar);

        /// <summary>
        /// 新しいステージが開いた知らせ（空なら出さない）
        /// </summary>
        public readonly record struct StageOpened(string Text);

        /// <summary>
        /// 実績を達成した知らせ（空なら出さない）
        /// </summary>
        public readonly record struct Achieved(string Text);

        /// <summary>
        /// 与ダメージの内訳
        /// </summary>
        /// <param name="Rows">多い順の行（1つも与えていなければ空）</param>
        /// <param name="Synergy">掛け合わせの回数と、与えたダメージの割合</param>
        public readonly record struct DamageShown(IReadOnlyList<DamageRow> Rows, string Synergy);

        /// <summary>
        /// 再出撃までの秒読み（空なら出さない）
        /// </summary>
        public readonly record struct CountdownChanged(string Text);

        /// <summary>
        /// ビルドを保存するボタンの表示
        /// </summary>
        /// <param name="Text">ボタンの文字（保存済みなら、どの枠にあるか）</param>
        /// <param name="CanSave">保存できるか（デバッグモードでは保存しない）</param>
        public readonly record struct SaveChanged(string Text, bool CanSave);

        /// <summary>
        /// 保存先を選ぶ画面を出す／隠す
        /// </summary>
        public readonly record struct SlotsShown(bool Visible, IReadOnlyList<BuildSlotView> Slots);

        /// <summary>
        /// 選んでいる保存先
        /// </summary>
        public readonly record struct SlotChanged(int Slot, InfoEntry Info, string ActionText);

        /// <summary>
        /// 強化への誘い
        /// </summary>
        /// <param name="Guidance">指揮官用AIの案内（デバッグモードでは強化できないので null）</param>
        /// <param name="CanUpgrade">今のコアでクイック強化できるか</param>
        public readonly record struct UpgradeInvited(NavigatorGuidance? Guidance, bool CanUpgrade);

        /// <summary>
        /// 自動クイック強化の切り替え
        /// </summary>
        /// <param name="Enabled">今の状態</param>
        /// <param name="Text">ボタンの文字</param>
        /// <param name="Visible">出すか（デバッグモードでは強化できないので出さない）</param>
        public readonly record struct AutoUpgradeShown(bool Enabled, string Text, bool Visible);

        /// <summary>
        /// クイック強化のウィンドウを出す（null なら閉じる）
        /// </summary>
        public readonly record struct UpgradeShown(UpgradeView? View);
    }

    /// <summary>
    /// 結果を表示用の文字にする
    /// </summary>
    public static Output.UpdateDisplay ToDisplay(BattleResult result, RecordOutcome outcome) => new(
        $"Score: {result.Score}",
        $"Time: {TimeText.Format(result.TimeSeconds)}",
        $"Threat LV {result.ThreatLevel}   Kills {result.Kills}   Boss {result.Bosses}\n"
            + $"Max DMG {CompactNumber.Of((int)result.MaxDamage)}/min   Max DPS {CompactNumber.Of((int)MathF.Round(result.MaxDps))}",
        $"Best: {outcome.Records.BestScore}   {TimeText.Format(outcome.Records.BestTimeSeconds)}",
        outcome.IsBestScore || outcome.IsBestTime);

    /// <summary>
    /// 持ち帰ったコアを表示用の文字にする
    /// </summary>
    public static Output.CoresChanged ToCores(int earned, long owned, bool debug) => debug
        ? new Output.CoresChanged("", false)
        : new Output.CoresChanged($"コア +{earned}（所持 {ProgressText.Cores(owned)}）", true);

    /// <summary>
    /// 与ダメージの内訳を表示用にする
    /// </summary>
    public static Output.DamageShown ToDamage(DamageReport? report)
    {
        float total = report?.Shares.Sum(share => share.Damage) ?? 0f;
        if (report is null || total <= 0f)
        {
            return new Output.DamageShown(Array.Empty<DamageRow>(), "");
        }
        List<DamageShare> shares = report.Shares.OrderByDescending(share => share.Damage).ToList();
        DamageShare? best = shares.Find(share => share.IsWeapon);
        if (shares.Count > DAMAGE_ROWS)
        {
            float rest = shares.Skip(DAMAGE_ROWS - 1).Sum(share => share.Damage);
            shares = shares.Take(DAMAGE_ROWS - 1).Append(new DamageShare(OTHERS, "", rest, false)).ToList();
        }
        float most = shares.Max(share => share.Damage);
        DamageRow[] rows = shares
            .Select(share => new DamageRow(share.Name, share.IconPath, share.Damage / most, $"{100f * share.Damage / total:0}%", share == best))
            .ToArray();
        float extra = 100f * report.ReactionDamage / total;
        string synergy = report.ReactionCount == 0
            ? "掛け合わせなし（違う属性の武器を並べると起きる）"
            // 電解など、武器や状態異常の側を強める掛け合わせだけなら、割合は出さない
            : $"掛け合わせ {report.ReactionCount}回{(extra >= 1f ? $" / 与ダメージの {extra:0}%" : "")}";
        return new Output.DamageShown(rows, synergy);
    }

    /// <summary>
    /// 新しいステージが開いた知らせ
    /// </summary>
    public static string StageOpenedText(StageDefinition? stage) =>
        stage is null ? "" : $"新しいステージ「{stage.Name}」に出撃できる！";

    /// <summary>
    /// 実績を達成した知らせ（多いときは最初の1つと残りの数）
    /// </summary>
    public static string AchievedText(IReadOnlyList<AchievementDefinition>? achieved) => achieved switch
    {
        null or { Count: 0 } => "",
        { Count: 1 } => $"実績達成「{achieved[0].Name}」",
        _ => $"実績達成「{achieved[0].Name}」ほか{achieved.Count - 1}つ",
    };

    /// <summary>
    /// ビルドを保存するボタンの表示
    /// </summary>
    public static Output.SaveChanged ToSave(ISaveRepo saveRepo, bool debug)
    {
        int saved = saveRepo.Builds.Find(saveRepo.Loadout);
        return new Output.SaveChanged(
            saved >= 0 ? $"保存済み: {BuildInfo.NameOf(saved)}" : "ビルドを保存", !debug && saveRepo.Loadout is not null);
    }

    /// <summary>
    /// 強化への誘い
    /// </summary>
    public static Output.UpgradeInvited ToInvitation(bool canUpgrade, bool debug) => debug
        ? new Output.UpgradeInvited(null, false)
        : new Output.UpgradeInvited(canUpgrade ? NavigatorGuidance.Upgrade : NavigatorGuidance.SaveCores, canUpgrade);

    /// <summary>
    /// 自動クイック強化の切り替えの表示
    /// </summary>
    public static Output.AutoUpgradeShown ToAutoUpgrade(bool enabled, bool debug) =>
        new(enabled, $"自動クイック強化 {(enabled ? "ON" : "OFF")}", !debug);

    /// <summary>
    /// クイック強化の内容を表示用にする
    /// </summary>
    /// <param name="plan">内容</param>
    /// <param name="confirming">強化するか聞いている（false なら、もう強化した知らせ）</param>
    public static UpgradeView ToView(QuickUpgradePlan plan, bool confirming) => new(
        confirming ? "クイック強化" : "自動で強化しました",
        $"コア -{ProgressText.Cores(plan.Cost)}（残り {ProgressText.Cores(plan.After.Cores)}）",
        plan.Steps.Select(step => new UpgradeRow(
            step.Item.Name, step.Item.IconPath, $"LV {step.Before} → {step.After}", step.EffectText)).ToArray(),
        confirming);

    /// <summary>
    /// 秒読みの表示
    /// </summary>
    public static string CountdownText(float left) => $"Next battle in {(int)MathF.Ceiling(Math.Max(0f, left))}";
}

/// <summary>
/// 状態定義
/// </summary>
[StateDiagram]
public abstract partial record ResultUIState : LogicBlockState
{
    /// <summary>
    /// 次の戦闘へ移る
    /// </summary>
    protected Type Restart(GameEntry entry)
    {
        Get<IAppRepo>().RequestRestartGame(entry);
        return To<Leaving>();
    }

    /// <summary>
    /// 今の装備をクイック強化した場合の内容
    /// </summary>
    protected QuickUpgradePlan PlanUpgrade() =>
        QuickUpgrade.Plan(Get<IProgressRepo>().Progress.Value, Get<IGameRepo>().ToLoadout());

    /// <summary>
    /// 秒読みを出す
    /// </summary>
    protected void NotifyCountdown(string text) => Output(new ResultUILogic.Output.CountdownChanged(text));

    /// <summary>
    /// バトルの終わりを待つ
    /// </summary>
    public record Waiting : ResultUIState, IGet<ResultUILogic.Input.Shown>
    {
        public Waiting()
        {
            // GameOver ではなく BattleEnded を待つ（記録と自己ベストの比較が済んでいるのはこの時点）
            this.OnEnter(() => Get<IGameRepo>().BattleEnded += OnBattleEnded);
            this.OnExit(() => Get<IGameRepo>().BattleEnded -= OnBattleEnded);
        }

        private void OnBattleEnded() => Input(new ResultUILogic.Input.Shown());

        public Type On(in ResultUILogic.Input.Shown input) => To<Showing>();
    }

    /// <summary>
    /// 結果を表示中
    /// </summary>
    public record Showing : ResultUIState,
        IGet<ResultUILogic.Input.Tick>,
        IGet<ResultUILogic.Input.RetryPressed>,
        IGet<ResultUILogic.Input.LoadoutPressed>,
        IGet<ResultUILogic.Input.HangarPressed>,
        IGet<ResultUILogic.Input.SavePressed>,
        IGet<ResultUILogic.Input.UpgradePressed>,
        IGet<ResultUILogic.Input.AutoUpgradeToggled>,
        IGet<ResultUILogic.Input.TitlePressed>
    {
        /// <summary>
        /// 自動で再出撃するか（OnEnterで初期化する）
        /// </summary>
        private bool _auto;

        private float _left;

        private string _shownText = "";

        public Showing()
        {
            this.OnEnter(() =>
            {
                IGameRepo gameRepo = Get<IGameRepo>();
                bool debug = Get<IAppRepo>().IsDebugMode;
                Output(ResultUILogic.ToDisplay(gameRepo.Result, gameRepo.Outcome));
                Output(ResultUILogic.ToDamage(gameRepo.Result.Damage));
                Output(ResultUILogic.ToCores(
                    gameRepo.Reward.Cores, Get<IProgressRepo>().Progress.Value.Cores, debug));
                Output(new ResultUILogic.Output.StageOpened(ResultUILogic.StageOpenedText(gameRepo.Reward.OpenedStage)));
                Output(new ResultUILogic.Output.Achieved(ResultUILogic.AchievedText(gameRepo.Reward.Achieved)));
                Output(ResultUILogic.ToSave(Get<ISaveRepo>(), debug));
                Output(ResultUILogic.ToInvitation(PlanUpgrade().HasSteps, debug));
                RestartCountdown();
            });
        }

        /// <summary>
        /// 今の設定に合わせて、切り替えの表示と秒読みを最初からやり直す
        /// </summary>
        private void RestartCountdown()
        {
            PlaySettings settings = Get<ISaveRepo>().Settings;
            _auto = settings.AutoMode || settings.AutoQuickUpgrade;
            _left = ResultUILogic.AUTO_REDEPLOY_DELAY;
            _shownText = "";
            Output(ResultUILogic.ToAutoUpgrade(settings.AutoQuickUpgrade, Get<IAppRepo>().IsDebugMode));
            ShowCountdown();
        }

        /// <summary>
        /// 切り替えたら、設定に残して秒読みをやり直す
        /// </summary>
        public Type On(in ResultUILogic.Input.AutoUpgradeToggled input)
        {
            ISaveRepo saveRepo = Get<ISaveRepo>();
            saveRepo.SetSettings(saveRepo.Settings with { AutoQuickUpgrade = input.Enabled });
            saveRepo.Flush();
            RestartCountdown();
            return ToSelf();
        }

        public Type On(in ResultUILogic.Input.Tick input)
        {
            if (!_auto)
            {
                return ToSelf();
            }
            _left -= input.Delta;
            if (_left <= 0f)
            {
                return Get<ISaveRepo>().Settings.AutoQuickUpgrade ? UpgradeAndRestart() : Restart(GameEntry.LastLoadout);
            }
            ShowCountdown();
            return ToSelf();
        }

        public Type On(in ResultUILogic.Input.RetryPressed input) => Restart(GameEntry.LastLoadout);

        public Type On(in ResultUILogic.Input.LoadoutPressed input) => Restart(GameEntry.SelectLoadout);

        /// <summary>
        /// 格納庫を見ている間は秒読みを止める
        /// </summary>
        public Type On(in ResultUILogic.Input.HangarPressed input) =>
            Get<IAppRepo>().IsDebugMode ? ToSelf() : To<InHangar>();

        /// <summary>
        /// 保存先を選んでいる間は秒読みを止める
        /// </summary>
        public Type On(in ResultUILogic.Input.SavePressed input) =>
            Get<IAppRepo>().IsDebugMode || Get<ISaveRepo>().Loadout is null ? ToSelf() : To<SavingBuild>();

        /// <summary>
        /// 強化の内容を確かめている間は秒読みを止める
        /// </summary>
        public Type On(in ResultUILogic.Input.UpgradePressed input) =>
            Get<IAppRepo>().IsDebugMode || !PlanUpgrade().HasSteps ? ToSelf() : To<Upgrading>();

        /// <summary>
        /// 装備を強化し、内容を見せてから次の戦闘へ移る（強化できるものがなければ、そのまま移る）
        /// </summary>
        private Type UpgradeAndRestart()
        {
            QuickUpgradePlan plan = Get<IProgressRepo>().ApplyQuickUpgrade(Get<IGameRepo>().ToLoadout());
            if (!plan.HasSteps)
            {
                return Restart(GameEntry.LastLoadout);
            }
            Get<AutoUpgraded>().Plan = plan;
            return To<AutoUpgraded>();
        }

        public Type On(in ResultUILogic.Input.TitlePressed input)
        {
            Get<IAppRepo>().RequestGoToMenu();
            return To<Leaving>();
        }

        /// <summary>
        /// 秒の表示が変わったときだけ出力する
        /// </summary>
        private void ShowCountdown()
        {
            string text = _auto ? ResultUILogic.CountdownText(_left) : "";
            if (text != _shownText || text.Length == 0)
            {
                _shownText = text;
                NotifyCountdown(text);
            }
        }
    }

    /// <summary>
    /// 格納庫を開いている（閉じたら結果の表示に戻り、秒読みを最初からやり直す）
    /// </summary>
    public record InHangar : ResultUIState, IGet<ResultUILogic.Input.HangarClosed>
    {
        public InHangar()
        {
            this.OnEnter(() => Get<IAppRepo>().HangarClosed += OnHangarClosed);
            this.OnEnter(() => Get<IAppRepo>().RequestHangar());
            this.OnExit(() => Get<IAppRepo>().HangarClosed -= OnHangarClosed);
        }

        private void OnHangarClosed() => Input(new ResultUILogic.Input.HangarClosed());

        public Type On(in ResultUILogic.Input.HangarClosed input) => To<Showing>();
    }

    /// <summary>
    /// 今の構成を保存する枠を選んでいる（終えたら結果の表示に戻り、秒読みを最初からやり直す）
    /// </summary>
    public record SavingBuild : ResultUIState,
        IGet<ResultUILogic.Input.SlotSelected>,
        IGet<ResultUILogic.Input.SaveConfirmed>,
        IGet<ResultUILogic.Input.SaveCancelled>
    {
        /// <summary>
        /// 選んでいる枠（OnEnterで初期化する）
        /// </summary>
        private int _slot;

        public SavingBuild()
        {
            this.OnEnter(() =>
            {
                IReadOnlyList<Loadout?> builds = Get<ISaveRepo>().Builds;
                Output(new ResultUILogic.Output.SlotsShown(true, BuildInfo.Views(builds)));
                // 空いている枠を選んだ状態で始める（空きがなければ先頭）
                Select(Math.Max(0, builds.IndexWhere(build => build is null)));
            });
            this.OnExit(() => Output(new ResultUILogic.Output.SlotsShown(false, Array.Empty<BuildSlotView>())));
        }

        private void Select(int slot)
        {
            _slot = slot;
            Loadout? build = Get<ISaveRepo>().Builds[slot];
            Output(build is null
                ? new ResultUILogic.Output.SlotChanged(
                    slot, InfoEntry.Guide($"{BuildInfo.NameOf(slot)}に保存する", "今のバトルの武器・スキル・SP・クルー・ステージをまとめて残す。"), "保存する")
                : new ResultUILogic.Output.SlotChanged(slot, BuildInfo.Describe(BuildInfo.NameOf(slot), build), "上書きする"));
        }

        public Type On(in ResultUILogic.Input.SlotSelected input)
        {
            Select(input.Slot);
            return ToSelf();
        }

        public Type On(in ResultUILogic.Input.SaveConfirmed input)
        {
            ISaveRepo saveRepo = Get<ISaveRepo>();
            saveRepo.SetBuild(_slot, saveRepo.Loadout);
            return To<Showing>();
        }

        public Type On(in ResultUILogic.Input.SaveCancelled input) => To<Showing>();
    }

    /// <summary>
    /// クイック強化の内容を確かめている（終えたら結果の表示に戻り、秒読みを最初からやり直す）
    /// </summary>
    public record Upgrading : ResultUIState,
        IGet<ResultUILogic.Input.UpgradeConfirmed>,
        IGet<ResultUILogic.Input.UpgradeCancelled>
    {
        public Upgrading()
        {
            this.OnEnter(() =>
            {
                NotifyCountdown("");
                Output(new ResultUILogic.Output.UpgradeShown(ResultUILogic.ToView(PlanUpgrade(), confirming: true)));
            });
            this.OnExit(() => Output(new ResultUILogic.Output.UpgradeShown(null)));
        }

        public Type On(in ResultUILogic.Input.UpgradeConfirmed input)
        {
            Get<IProgressRepo>().ApplyQuickUpgrade(Get<IGameRepo>().ToLoadout());
            return To<Showing>();
        }

        public Type On(in ResultUILogic.Input.UpgradeCancelled input) => To<Showing>();
    }

    /// <summary>
    /// 自動で強化した内容を見せている（時間が来たら次の戦闘へ移る）
    /// </summary>
    public record AutoUpgraded : ResultUIState, IGet<ResultUILogic.Input.Tick>
    {
        /// <summary>
        /// 強化した内容（遷移する前に設定する）
        /// </summary>
        public QuickUpgradePlan Plan { get; set; } = default!;

        /// <summary>
        /// 残り時間（OnEnterで初期化する）
        /// </summary>
        private float _left;

        public AutoUpgraded()
        {
            this.OnEnter(() =>
            {
                _left = ResultUILogic.AUTO_UPGRADED_TIME;
                Output(new ResultUILogic.Output.UpgradeShown(ResultUILogic.ToView(Plan, confirming: false)));
                NotifyCountdown(ResultUILogic.CountdownText(_left));
            });
        }

        public Type On(in ResultUILogic.Input.Tick input)
        {
            _left -= input.Delta;
            if (_left <= 0f)
            {
                return Restart(GameEntry.LastLoadout);
            }
            NotifyCountdown(ResultUILogic.CountdownText(_left));
            return ToSelf();
        }
    }

    /// <summary>
    /// 画面の移り変わり中（二重に進まないよう、何も受け付けない）
    /// </summary>
    public record Leaving : ResultUIState;
}
