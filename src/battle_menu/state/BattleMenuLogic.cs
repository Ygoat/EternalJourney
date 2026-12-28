namespace EternalJourney.BattleMenu.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// バトルメニューロジックインターフェース
/// </summary>
public interface IBattleMenuLogic : ILogicBlock;

/// <summary>
/// バトルメニューロジック（一時停止・タイトルへ戻る・リザルトへ進む・音量調整）
/// </summary>
[Meta]
public partial class BattleMenuLogic : LogicBlock, IBattleMenuLogic
{
    public BattleMenuLogic()
    {
        // ステートを事前確保
        Set(new BattleMenuState.Waiting());
        Set(new BattleMenuState.Closed());
        Set(new BattleMenuState.Open());
        Set(new BattleMenuState.Unavailable());
    }

    /// <summary>
    /// 音量の表示（例: 80%）
    /// </summary>
    public static string VolumeText(float volume) => $"{MathF.Round(volume * 100f):0}%";

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// メニューボタン押下
        /// </summary>
        public readonly record struct MenuPressed;

        /// <summary>
        /// 再開ボタン押下
        /// </summary>
        public readonly record struct ResumePressed;

        /// <summary>
        /// タイトルへ戻るボタン押下
        /// </summary>
        public readonly record struct TitlePressed;

        /// <summary>
        /// リザルトへ進むボタン押下
        /// </summary>
        public readonly record struct ResultPressed;

        /// <summary>
        /// 音量スライダーの変更
        /// </summary>
        public readonly record struct VolumeChanged(float Volume);

        /// <summary>
        /// BGM の音量スライダーの変更
        /// </summary>
        public readonly record struct BgmVolumeChanged(float Volume);

        /// <summary>
        /// Auto モードの方針の選択
        /// </summary>
        public readonly record struct PolicySelected(ResearchPolicy Policy);

        /// <summary>
        /// バトル開始
        /// </summary>
        public readonly record struct BattleStarted;

        /// <summary>
        /// ゲームオーバー
        /// </summary>
        public readonly record struct GameOver;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// メニューを開いた
        /// </summary>
        /// <param name="Volume">現在の音量（0〜1）</param>
        /// <param name="VolumeText">音量の表示</param>
        /// <param name="BgmVolume">現在の BGM の音量（0〜1）</param>
        /// <param name="BgmVolumeText">BGM の音量の表示</param>
        public readonly record struct Opened(float Volume, string VolumeText, float BgmVolume, string BgmVolumeText);

        /// <summary>
        /// メニューを閉じた
        /// </summary>
        public readonly record struct Closed;

        /// <summary>
        /// 音量が変わった
        /// </summary>
        public readonly record struct VolumeChanged(float Volume, string VolumeText);

        /// <summary>
        /// BGM の音量が変わった
        /// </summary>
        public readonly record struct BgmVolumeChanged(float Volume, string VolumeText);

        /// <summary>
        /// Auto モードの方針が変わった
        /// </summary>
        public readonly record struct PolicyChanged(ResearchPolicy Policy);

        /// <summary>
        /// メニューを隠す（バトル開始前・ゲームオーバー後・画面遷移中）
        /// </summary>
        public readonly record struct Hidden;
    }
}

/// <summary>
/// バトルメニュー状態定義
/// </summary>
[StateDiagram]
public abstract partial record BattleMenuState : LogicBlockState
{
    /// <summary>
    /// バトル開始待ち
    /// </summary>
    public record Waiting : BattleMenuState, IGet<BattleMenuLogic.Input.BattleStarted>
    {
        public Waiting()
        {
            this.OnEnter(() =>
            {
                Get<IBattleRepo>().BattleStarted += OnBattleStarted;
                Output(new BattleMenuLogic.Output.Hidden());
            });
            this.OnExit(() => Get<IBattleRepo>().BattleStarted -= OnBattleStarted);
        }

        private void OnBattleStarted() => Input(new BattleMenuLogic.Input.BattleStarted());

        public Type On(in BattleMenuLogic.Input.BattleStarted input) => To<Closed>();
    }

    /// <summary>
    /// 閉じている（バトルUIのメニューボタンからの要求を待つ）
    /// </summary>
    public record Closed : BattleMenuState,
        IGet<BattleMenuLogic.Input.MenuPressed>,
        IGet<BattleMenuLogic.Input.GameOver>
    {
        public Closed()
        {
            this.OnEnter(() =>
            {
                Get<IBattleRepo>().GameOverOccurred += OnGameOver;
                Get<IBattleRepo>().MenuRequested += OnMenuRequested;
                Output(new BattleMenuLogic.Output.Closed());
            });
            this.OnExit(() =>
            {
                Get<IBattleRepo>().MenuRequested -= OnMenuRequested;
                Get<IBattleRepo>().GameOverOccurred -= OnGameOver;
            });
        }

        private void OnGameOver() => Input(new BattleMenuLogic.Input.GameOver());

        private void OnMenuRequested() => Input(new BattleMenuLogic.Input.MenuPressed());

        public Type On(in BattleMenuLogic.Input.MenuPressed input)
        {
            Get<IBattleRepo>().SetPaused(PauseReason.Menu, true);
            return To<Open>();
        }

        public Type On(in BattleMenuLogic.Input.GameOver input) => To<Unavailable>();
    }

    /// <summary>
    /// 開いている（バトルは一時停止）
    /// </summary>
    public record Open : BattleMenuState,
        IGet<BattleMenuLogic.Input.ResumePressed>,
        IGet<BattleMenuLogic.Input.TitlePressed>,
        IGet<BattleMenuLogic.Input.ResultPressed>,
        IGet<BattleMenuLogic.Input.VolumeChanged>,
        IGet<BattleMenuLogic.Input.BgmVolumeChanged>,
        IGet<BattleMenuLogic.Input.PolicySelected>
    {
        public Open()
        {
            this.OnEnter(() =>
            {
                float volume = Get<IAppRepo>().MasterVolume.Value;
                float bgm = Get<IAppRepo>().BgmVolume.Value;
                Output(new BattleMenuLogic.Output.Opened(
                    volume, BattleMenuLogic.VolumeText(volume), bgm, BattleMenuLogic.VolumeText(bgm)));
                NotifyPolicy();
            });
        }

        public Type On(in BattleMenuLogic.Input.ResumePressed input)
        {
            Get<IBattleRepo>().SetPaused(PauseReason.Menu, false);
            return To<Closed>();
        }

        public Type On(in BattleMenuLogic.Input.TitlePressed input)
        {
            Get<IBattleRepo>().SetPaused(PauseReason.Menu, false);
            Get<IAppRepo>().RequestGoToMenu();
            return To<Unavailable>();
        }

        public Type On(in BattleMenuLogic.Input.ResultPressed input)
        {
            // 現在のスコアのままゲームオーバーと同じ流れでリザルトへ進む
            Get<IBattleRepo>().SetPaused(PauseReason.Menu, false);
            Get<IBattleRepo>().NotifyGameOver();
            return To<Unavailable>();
        }

        public Type On(in BattleMenuLogic.Input.VolumeChanged input)
        {
            IAppRepo appRepo = Get<IAppRepo>();
            appRepo.SetMasterVolume(input.Volume);
            float volume = appRepo.MasterVolume.Value;
            Output(new BattleMenuLogic.Output.VolumeChanged(volume, BattleMenuLogic.VolumeText(volume)));
            return ToSelf();
        }

        public Type On(in BattleMenuLogic.Input.BgmVolumeChanged input)
        {
            IAppRepo appRepo = Get<IAppRepo>();
            appRepo.SetBgmVolume(input.Volume);
            float volume = appRepo.BgmVolume.Value;
            Output(new BattleMenuLogic.Output.BgmVolumeChanged(volume, BattleMenuLogic.VolumeText(volume)));
            return ToSelf();
        }

        public Type On(in BattleMenuLogic.Input.PolicySelected input)
        {
            ISaveRepo saveRepo = Get<ISaveRepo>();
            saveRepo.SetSettings(saveRepo.Settings with { ResearchPolicy = input.Policy });
            NotifyPolicy();
            return ToSelf();
        }

        private void NotifyPolicy() =>
            Output(new BattleMenuLogic.Output.PolicyChanged(Get<ISaveRepo>().Settings.ResearchPolicy));
    }

    /// <summary>
    /// 使えない（ゲームオーバー後・画面遷移中）
    /// </summary>
    public record Unavailable : BattleMenuState
    {
        public Unavailable()
        {
            this.OnEnter(() => Output(new BattleMenuLogic.Output.Hidden()));
        }
    }
}
