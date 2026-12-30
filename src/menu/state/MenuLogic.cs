namespace EternalJourney.Menu.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Utils;

/// <summary>
/// タイトル画面ロジックインターフェース
/// </summary>
public interface IMenuLogic : ILogicBlock;

/// <summary>
/// タイトル画面の演出の順番を決めるロジック。
/// ロゴのフェードイン → ボタンのフェードイン → デモ戦闘の開始（画面タップで演出を飛ばせる）
/// </summary>
[Meta]
public partial class MenuLogic : LogicBlock, IMenuLogic
{
    public MenuLogic()
    {
        // ステートを事前確保
        Set(new MenuState.Inactive());
        Set(new MenuState.LogoIntro());
        Set(new MenuState.ButtonsIntro());
        Set(new MenuState.Ready());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// タイトル画面が表示された
        /// </summary>
        public readonly record struct Shown;

        /// <summary>
        /// タイトル画面が隠れた
        /// </summary>
        public readonly record struct Hidden;

        /// <summary>
        /// ロゴのフェードインが終わった
        /// </summary>
        public readonly record struct LogoShown;

        /// <summary>
        /// ボタンのフェードインが終わった
        /// </summary>
        public readonly record struct ButtonsShown;

        /// <summary>
        /// 演出を飛ばす（画面タップ）
        /// </summary>
        public readonly record struct Skip;

        /// <summary>
        /// 格納庫ボタンを押した
        /// </summary>
        public readonly record struct HangarPressed;

        /// <summary>
        /// 図鑑ボタンを押した
        /// </summary>
        public readonly record struct CodexPressed;

        /// <summary>
        /// オプションボタンを押した
        /// </summary>
        public readonly record struct OptionsPressed;

        /// <summary>
        /// スタートボタンを押した
        /// </summary>
        public readonly record struct StartPressed;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 演出前の状態に戻す（ロゴ・ボタンを隠し、デモを止める）
        /// </summary>
        public readonly record struct Reset;

        /// <summary>
        /// ロゴをフェードインする
        /// </summary>
        public readonly record struct FadeInLogo;

        /// <summary>
        /// ボタンをフェードインする
        /// </summary>
        public readonly record struct FadeInButtons;

        /// <summary>
        /// ロゴとボタンをすぐに出しきる
        /// </summary>
        public readonly record struct ShowAllNow;

        /// <summary>
        /// 前回の出撃の内容を表示する
        /// </summary>
        /// <param name="RecordText">自己ベストの表示（まだなければ空）</param>
        public readonly record struct ShowLastPlay(string RecordText);

        /// <summary>
        /// 持っているコアの表示
        /// </summary>
        public readonly record struct CoresChanged(string Text);

        /// <summary>
        /// 受け取れる実績の知らせ（空なら出さない）
        /// </summary>
        public readonly record struct ClaimableChanged(string Text);

        /// <summary>
        /// 背景のデモ戦闘を始める
        /// </summary>
        public readonly record struct StartDemo;
    }

    /// <summary>
    /// 受け取れる実績の数を表示用の文字にする
    /// </summary>
    public static string ClaimableText(int count) => count > 0 ? $"受取 {count}" : "";

    /// <summary>
    /// セーブデータから、タイトルに出す前回の内容を作る
    /// </summary>
    public static Output.ShowLastPlay ToLastPlay(ISaveRepo saveRepo)
    {
        PlayRecords records = saveRepo.Records;
        string record = records.TotalBattles > 0
            ? $"Best: {records.BestScore}   {TimeText.Format(records.BestTimeSeconds)}   Battles: {records.TotalBattles}"
            : "";
        return new Output.ShowLastPlay(record);
    }
}

/// <summary>
/// タイトル画面状態定義
/// </summary>
[StateDiagram]
public abstract partial record MenuState : LogicBlockState
{
    /// <summary>
    /// 非表示
    /// </summary>
    public record Inactive : MenuState, IGet<MenuLogic.Input.Shown>
    {
        public Inactive()
        {
            this.OnEnter(() => Output(new MenuLogic.Output.Reset()));
        }

        public Type On(in MenuLogic.Input.Shown input)
        {
            NotifyProgress();
            return To<LogoIntro>();
        }
    }

    /// <summary>
    /// 出撃する（前回の構成があれば装備の一覧を挟み、なければ選択画面から始める）
    /// </summary>
    protected void Launch()
    {
        IAppRepo appRepo = Get<IAppRepo>();
        if (Get<ISaveRepo>().Loadout is null)
        {
            appRepo.RequestLaunch(GameEntry.SelectLoadout);
        }
        else
        {
            appRepo.RequestBriefing();
        }
    }

    /// <summary>
    /// 自己ベストと、コアと、受け取れる実績を表示に反映する
    /// </summary>
    protected void NotifyProgress()
    {
        IProgressRepo repo = Get<IProgressRepo>();
        Output(MenuLogic.ToLastPlay(Get<ISaveRepo>()));
        Output(new MenuLogic.Output.CoresChanged(ProgressText.Cores(repo.Progress.Value.Cores)));
        Output(new MenuLogic.Output.ClaimableChanged(MenuLogic.ClaimableText(repo.ClaimableAchievements.Count)));
    }

    /// <summary>
    /// 表示中（隠れたら最初に戻る）
    /// </summary>
    public abstract record Showing : MenuState, IGet<MenuLogic.Input.Hidden>
    {
        public Type On(in MenuLogic.Input.Hidden input) => To<Inactive>();
    }

    /// <summary>
    /// ロゴのフェードイン中
    /// </summary>
    public record LogoIntro : Showing, IGet<MenuLogic.Input.LogoShown>, IGet<MenuLogic.Input.Skip>
    {
        public LogoIntro()
        {
            this.OnEnter(() => Output(new MenuLogic.Output.FadeInLogo()));
        }

        public Type On(in MenuLogic.Input.LogoShown input) => To<ButtonsIntro>();

        public Type On(in MenuLogic.Input.Skip input)
        {
            Output(new MenuLogic.Output.ShowAllNow());
            return To<Ready>();
        }
    }

    /// <summary>
    /// ボタンのフェードイン中
    /// </summary>
    public record ButtonsIntro : Showing, IGet<MenuLogic.Input.ButtonsShown>, IGet<MenuLogic.Input.Skip>, IGet<MenuLogic.Input.HangarPressed>, IGet<MenuLogic.Input.CodexPressed>, IGet<MenuLogic.Input.OptionsPressed>, IGet<MenuLogic.Input.StartPressed>
    {
        public ButtonsIntro()
        {
            this.OnEnter(() => Output(new MenuLogic.Output.FadeInButtons()));
        }

        public Type On(in MenuLogic.Input.ButtonsShown input) => To<Ready>();

        public Type On(in MenuLogic.Input.HangarPressed input)
        {
            Output(new MenuLogic.Output.ShowAllNow());
            Get<IAppRepo>().RequestHangar();
            return To<Ready>();
        }

        public Type On(in MenuLogic.Input.CodexPressed input)
        {
            Output(new MenuLogic.Output.ShowAllNow());
            Get<IAppRepo>().RequestCodex();
            return To<Ready>();
        }

        public Type On(in MenuLogic.Input.OptionsPressed input)
        {
            Output(new MenuLogic.Output.ShowAllNow());
            Get<IAppRepo>().RequestOptions();
            return To<Ready>();
        }

        public Type On(in MenuLogic.Input.StartPressed input)
        {
            Output(new MenuLogic.Output.ShowAllNow());
            Launch();
            return To<Ready>();
        }

        public Type On(in MenuLogic.Input.Skip input)
        {
            Output(new MenuLogic.Output.ShowAllNow());
            return To<Ready>();
        }
    }

    /// <summary>
    /// 操作可能（背景でデモ戦闘が流れる）
    /// </summary>
    public record Ready : Showing, IGet<MenuLogic.Input.HangarPressed>, IGet<MenuLogic.Input.CodexPressed>, IGet<MenuLogic.Input.OptionsPressed>, IGet<MenuLogic.Input.StartPressed>
    {
        private AutoValue<ProgressData>.Binding? _progressBinding;

        public Ready()
        {
            this.OnEnter(() =>
            {
                // 格納庫で使ったぶんや、留守中・実績の報酬、データの消去をすぐに反映する
                _progressBinding = Get<IProgressRepo>().Progress.Bind();
                _progressBinding.OnValue(_ => NotifyProgress());
            });
            this.OnEnter(() => Output(new MenuLogic.Output.StartDemo()));
            this.OnExit(() =>
            {
                _progressBinding?.Dispose();
                _progressBinding = null;
            });
        }

        public Type On(in MenuLogic.Input.HangarPressed input)
        {
            Get<IAppRepo>().RequestHangar();
            return ToSelf();
        }

        public Type On(in MenuLogic.Input.CodexPressed input)
        {
            Get<IAppRepo>().RequestCodex();
            return ToSelf();
        }

        public Type On(in MenuLogic.Input.OptionsPressed input)
        {
            Get<IAppRepo>().RequestOptions();
            return ToSelf();
        }

        public Type On(in MenuLogic.Input.StartPressed input)
        {
            Launch();
            return ToSelf();
        }
    }
}
