namespace EternalJourney.Game.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Cores.Models.Audio;
using EternalJourney.Cores.Models.Display;
using EternalJourney.Cores.Models.Launch;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Game.Domain;

/// <summary>
/// ゲームロジックインターフェース
/// </summary>
public interface IGameLogic : ILogicBlock;

/// <summary>
/// ゲームロジック
/// </summary>
[Meta]
public partial class GameLogic : LogicBlock, IGameLogic
{
    public GameLogic()
    {
        // ステートを事前確保
        Set(new GameState.Booting());
        Set(new GameState.SelectStagePhase());
        Set(new GameState.SelectSkillPhase());
        Set(new GameState.SelectSpSkillPhase());
        Set(new GameState.SelectWeaponPhase());
        Set(new GameState.SelectCrewPhase());
        Set(new GameState.BattleInitPhase());
        Set(new GameState.LaunchPhase());
        Set(new GameState.BattleRunningPhase());
        Set(new GameState.CrashPhase());
        Set(new GameState.BattleEndingPhase());
        Set(new GameState.ResultPhase());
    }


    public static class Input
    {
        /// <summary>
        /// ゲームを始める
        /// </summary>
        public readonly record struct Begin;

        /// <summary>
        /// ステージ選択完了
        /// </summary>
        public readonly record struct StageSelected;

        /// <summary>
        /// スキル選択完了
        /// </summary>
        public readonly record struct SkillSelected;

        /// <summary>
        /// SPスキル選択完了
        /// </summary>
        public readonly record struct SpSkillSelected;

        /// <summary>
        /// 武器選択完了
        /// </summary>
        public readonly record struct WeaponSelected;

        /// <summary>
        /// クルー選択完了
        /// </summary>
        public readonly record struct CrewSelected;

        /// <summary>
        /// バトル初期化完了
        /// </summary>
        public readonly record struct BattleInitialized;

        /// <summary>
        /// 出撃ムービー終了
        /// </summary>
        public readonly record struct LaunchFinished;

        /// <summary>
        /// 不時着ムービー終了
        /// </summary>
        public readonly record struct CrashFinished;

        /// <summary>
        /// ゲームオーバー
        /// </summary>
        public readonly record struct GameOver;

        /// <summary>
        /// バトル終了完了
        /// </summary>
        public readonly record struct BattleEnded;

        /// <summary>
        /// 前の画面へ戻る
        /// </summary>
        public readonly record struct Back;
    }

    public static class Output
    {
        /// <summary>
        /// ステージ選択画面表示
        /// </summary>
        public readonly record struct ShowSelectStage;

        /// <summary>
        /// スキル選択画面表示
        /// </summary>
        public readonly record struct ShowSelectSkill;

        /// <summary>
        /// SPスキル選択画面表示
        /// </summary>
        public readonly record struct ShowSelectSpSkill;

        /// <summary>
        /// 武器選択画面表示
        /// </summary>
        public readonly record struct ShowSelectWeapon;

        /// <summary>
        /// クルー選択画面表示
        /// </summary>
        public readonly record struct ShowSelectCrew;

        /// <summary>
        /// バトル初期化
        /// </summary>
        public readonly record struct InitializeBattle(StageDefinition Stage);

        /// <summary>
        /// 出撃ムービーを流す
        /// </summary>
        public readonly record struct PlayLaunchMovie(LaunchScene Scene);

        /// <summary>
        /// 不時着ムービーを流す
        /// </summary>
        public readonly record struct PlayCrashMovie(LaunchScene Scene);

        /// <summary>
        /// バトル開始
        /// </summary>
        public readonly record struct StartBattle;

        /// <summary>
        /// バトル終了
        /// </summary>
        public readonly record struct EndBattle;

        /// <summary>
        /// リザルト表示
        /// </summary>
        public readonly record struct ShowResult;
    }

}

[StateDiagram]
public abstract partial record GameState : LogicBlockState
{
    /// <summary>
    /// 選んだステージの曲
    /// </summary>
    protected BgmTrack StageTrack => StageCatalog.Get(Get<IGameRepo>().SelectedStage).Track;

    /// <summary>
    /// 格納庫の扉を閉め、隠れている間に次の画面へ進む（選択画面どうしの行き来に挟む）
    /// </summary>
    protected void Cross(Action next) => Get<IAppRepo>().PlayTransition(ScreenCover.Door, next);

    /// <summary>
    /// 開始前。始め方（選択画面から／前回の構成ですぐ出撃）で行き先を分ける
    /// </summary>
    public record Booting : GameState, IGet<GameLogic.Input.Begin>
    {
        public Type On(in GameLogic.Input.Begin input)
        {
            IAppRepo appRepo = Get<IAppRepo>();
            // デバッグモードの構成には未解放のものが混ざるので、セーブの構成とは分ける
            Loadout? last = appRepo.IsDebugMode ? appRepo.DebugLoadout : Get<ISaveRepo>().Loadout;
            if (appRepo.Entry == GameEntry.LastLoadout && last is Loadout loadout)
            {
                // 開いていないステージを指すセーブ（手で書き換えられた等）は、最初のステージに直す
                Get<IGameRepo>().ApplyLoadout(
                    Get<IProgressRepo>().CanEnter(loadout.Stage) ? loadout : loadout with { Stage = StageId.Asteroid });
                return To<BattleInitPhase>();
            }
            return To<SelectStagePhase>();
        }
    }

    /// <summary>
    /// ステージ選択フェーズ
    /// </summary>
    public record SelectStagePhase : GameState, IGet<GameLogic.Input.StageSelected>, IGet<GameLogic.Input.Back>
    {
        public SelectStagePhase()
        {
            this.OnEnter(() => Get<IGameRepo>().StageSelected += OnStageSelected);
            this.OnEnter(() => Get<IGameRepo>().BackRequested += OnBackRequested);
            this.OnEnter(() => Output(new GameLogic.Output.ShowSelectStage()));
            this.OnExit(() => Get<IGameRepo>().BackRequested -= OnBackRequested);
            this.OnExit(() => Get<IGameRepo>().StageSelected -= OnStageSelected);
        }

        private void OnStageSelected() => Cross(() => Input(new GameLogic.Input.StageSelected()));

        public Type On(in GameLogic.Input.StageSelected input) => To<SelectWeaponPhase>();

        private void OnBackRequested() => Input(new GameLogic.Input.Back());

        /// <summary>
        /// 最初の選択画面から戻るとタイトルへ戻る
        /// </summary>
        public Type On(in GameLogic.Input.Back input)
        {
            Get<IAppRepo>().RequestGoToMenu();
            return ToSelf();
        }
    }

    /// <summary>
    /// 武器選択フェーズ
    /// </summary>
    public record SelectWeaponPhase : GameState, IGet<GameLogic.Input.WeaponSelected>, IGet<GameLogic.Input.Back>
    {
        public SelectWeaponPhase()
        {
            this.OnEnter(() => Get<IGameRepo>().WeaponSelected += OnWeaponSelected);
            this.OnEnter(() => Get<IGameRepo>().BackRequested += OnBackRequested);
            this.OnEnter(() => Output(new GameLogic.Output.ShowSelectWeapon()));
            this.OnExit(() => Get<IGameRepo>().BackRequested -= OnBackRequested);
            this.OnExit(() => Get<IGameRepo>().WeaponSelected -= OnWeaponSelected);
        }

        private void OnWeaponSelected() => Cross(() => Input(new GameLogic.Input.WeaponSelected()));

        public Type On(in GameLogic.Input.WeaponSelected input) => To<SelectSkillPhase>();

        private void OnBackRequested() => Cross(() => Input(new GameLogic.Input.Back()));

        /// <summary>
        /// 前の選択画面へ戻る（選択内容はそれぞれの画面に残る）
        /// </summary>
        public Type On(in GameLogic.Input.Back input) => To<SelectStagePhase>();
    }

    /// <summary>
    /// スキル選択フェーズ
    /// </summary>
    public record SelectSkillPhase : GameState, IGet<GameLogic.Input.SkillSelected>, IGet<GameLogic.Input.Back>
    {
        public SelectSkillPhase()
        {
            this.OnEnter(() => Get<IGameRepo>().SkillSelected += OnSkillSelected);
            this.OnEnter(() => Get<IGameRepo>().BackRequested += OnBackRequested);
            this.OnEnter(() => Output(new GameLogic.Output.ShowSelectSkill()));
            this.OnExit(() => Get<IGameRepo>().BackRequested -= OnBackRequested);
            this.OnExit(() => Get<IGameRepo>().SkillSelected -= OnSkillSelected);
        }

        private void OnSkillSelected() => Cross(() => Input(new GameLogic.Input.SkillSelected()));

        public Type On(in GameLogic.Input.SkillSelected input) => To<SelectSpSkillPhase>();

        private void OnBackRequested() => Cross(() => Input(new GameLogic.Input.Back()));

        /// <summary>
        /// 前の選択画面へ戻る（選択内容はそれぞれの画面に残る）
        /// </summary>
        public Type On(in GameLogic.Input.Back input) => To<SelectWeaponPhase>();
    }

    /// <summary>
    /// SPスキル選択フェーズ
    /// </summary>
    public record SelectSpSkillPhase : GameState, IGet<GameLogic.Input.SpSkillSelected>, IGet<GameLogic.Input.Back>
    {
        public SelectSpSkillPhase()
        {
            this.OnEnter(() => Get<IGameRepo>().SpSkillSelected += OnSpSkillSelected);
            this.OnEnter(() => Get<IGameRepo>().BackRequested += OnBackRequested);
            this.OnEnter(() => Output(new GameLogic.Output.ShowSelectSpSkill()));
            this.OnExit(() => Get<IGameRepo>().BackRequested -= OnBackRequested);
            this.OnExit(() => Get<IGameRepo>().SpSkillSelected -= OnSpSkillSelected);
        }

        private void OnSpSkillSelected() => Cross(() => Input(new GameLogic.Input.SpSkillSelected()));

        public Type On(in GameLogic.Input.SpSkillSelected input) => To<SelectCrewPhase>();

        private void OnBackRequested() => Cross(() => Input(new GameLogic.Input.Back()));

        /// <summary>
        /// 前の選択画面へ戻る（選択内容はそれぞれの画面に残る）
        /// </summary>
        public Type On(in GameLogic.Input.Back input) => To<SelectSkillPhase>();
    }

    /// <summary>
    /// クルー選択フェーズ
    /// </summary>
    public record SelectCrewPhase : GameState, IGet<GameLogic.Input.CrewSelected>, IGet<GameLogic.Input.Back>
    {
        public SelectCrewPhase()
        {
            this.OnEnter(() => Get<IGameRepo>().CrewSelected += OnCrewSelected);
            this.OnEnter(() => Get<IGameRepo>().BackRequested += OnBackRequested);
            this.OnEnter(() => Output(new GameLogic.Output.ShowSelectCrew()));
            this.OnExit(() => Get<IGameRepo>().BackRequested -= OnBackRequested);
            this.OnExit(() => Get<IGameRepo>().CrewSelected -= OnCrewSelected);
        }

        private void OnCrewSelected() => Cross(() => Input(new GameLogic.Input.CrewSelected()));

        /// <summary>
        /// 選び終わったら、次から1ボタンで出撃できるよう構成を保存する
        /// </summary>
        public Type On(in GameLogic.Input.CrewSelected input)
        {
            Loadout loadout = Get<IGameRepo>().ToLoadout();
            IAppRepo appRepo = Get<IAppRepo>();
            if (appRepo.IsDebugMode)
            {
                appRepo.SetDebugLoadout(loadout);
            }
            else
            {
                Get<ISaveRepo>().SetLoadout(loadout);
            }
            return To<BattleInitPhase>();
        }

        private void OnBackRequested() => Cross(() => Input(new GameLogic.Input.Back()));

        /// <summary>
        /// 前の選択画面へ戻る（選択内容はそれぞれの画面に残る）
        /// </summary>
        public Type On(in GameLogic.Input.Back input) => To<SelectSpSkillPhase>();
    }

    /// <summary>
    /// バトル初期化フェーズ
    /// </summary>
    public record BattleInitPhase : GameState, IGet<GameLogic.Input.BattleInitialized>
    {
        public BattleInitPhase()
        {
            this.OnEnter(() => Get<IGameRepo>().BattleInitialized += OnBattleInitialized);
            this.OnEnter(() =>
            {
                StageDefinition stage = StageCatalog.Get(Get<IGameRepo>().SelectedStage);
                Get<IAppRepo>().SetStage(stage.Id);
                Output(new GameLogic.Output.InitializeBattle(stage));
            });
            this.OnExit(() => Get<IGameRepo>().BattleInitialized -= OnBattleInitialized);
        }

        private void OnBattleInitialized() => Input(new GameLogic.Input.BattleInitialized());

        public Type On(in GameLogic.Input.BattleInitialized input) => To<LaunchPhase>();
    }

    /// <summary>
    /// 出撃ムービーを流すフェーズ（どのムービーかはランダム。不時着していれば、その場所から飛び立つ）
    /// </summary>
    public record LaunchPhase : GameState, IGet<GameLogic.Input.LaunchFinished>
    {
        public LaunchPhase()
        {
            this.OnEnter(() => Get<IGameRepo>().LaunchFinished += OnLaunchFinished);
            this.OnEnter(() =>
            {
                IAppRepo appRepo = Get<IAppRepo>();
                appRepo.PlayBgm(StageTrack);
                ISaveRepo saveRepo = Get<ISaveRepo>();
                LaunchScene scene = saveRepo.CrashSite is CrashSite site
                    ? CrashCatalog.RelaunchSceneOf(site)
                    : appRepo.NextLaunchScene();
                saveRepo.SetCrashSite(null);
                Output(new GameLogic.Output.PlayLaunchMovie(scene));
            });
            this.OnExit(() => Get<IGameRepo>().LaunchFinished -= OnLaunchFinished);
        }

        private void OnLaunchFinished() => Input(new GameLogic.Input.LaunchFinished());

        public Type On(in GameLogic.Input.LaunchFinished input) => To<BattleRunningPhase>();
    }

    /// <summary>
    /// バトル実行フェーズ
    /// </summary>
    public record BattleRunningPhase : GameState, IGet<GameLogic.Input.GameOver>
    {
        public BattleRunningPhase()
        {
            this.OnEnter(() => Get<IGameRepo>().GameOver += OnGameOver);
            this.OnEnter(() =>
            {
                Get<IAppRepo>().PlayBgm(StageTrack);
                Output(new GameLogic.Output.StartBattle());
            });
            this.OnExit(() => Get<IGameRepo>().GameOver -= OnGameOver);
        }

        private void OnGameOver() => Input(new GameLogic.Input.GameOver());

        public Type On(in GameLogic.Input.GameOver input)
        {
            IGameRepo gameRepo = Get<IGameRepo>();
            // デバッグモードの結果は記録に残さない
            if (Get<IAppRepo>().IsDebugMode)
            {
                gameRepo.SetOutcome(new RecordOutcome(false, false, Get<ISaveRepo>().Records));
            }
            else
            {
                gameRepo.SetOutcome(Get<ISaveRepo>().RecordBattle(gameRepo.Result));
            }
            gameRepo.SetReward(Get<IProgressRepo>().AddBattle(gameRepo.Result));
            return gameRepo.Result.Sunk ? To<CrashPhase>() : To<BattleEndingPhase>();
        }
    }

    /// <summary>
    /// 撃墜された船が近くの惑星へ不時着するムービーを流すフェーズ（次の出撃は、この場所から始まる）
    /// </summary>
    public record CrashPhase : GameState, IGet<GameLogic.Input.CrashFinished>
    {
        public CrashPhase()
        {
            this.OnEnter(() => Get<IGameRepo>().CrashFinished += OnCrashFinished);
            this.OnEnter(() =>
            {
                CrashSite site = Get<IAppRepo>().NextCrashSite(Get<IGameRepo>().SelectedStage);
                Get<ISaveRepo>().SetCrashSite(site);
                Output(new GameLogic.Output.PlayCrashMovie(CrashCatalog.CrashSceneOf(site)));
            });
            this.OnExit(() => Get<IGameRepo>().CrashFinished -= OnCrashFinished);
        }

        private void OnCrashFinished() => Input(new GameLogic.Input.CrashFinished());

        public Type On(in GameLogic.Input.CrashFinished input) => To<BattleEndingPhase>();
    }

    /// <summary>
    /// バトル終了フェーズ
    /// </summary>
    public record BattleEndingPhase : GameState, IGet<GameLogic.Input.BattleEnded>
    {
        public BattleEndingPhase()
        {
            this.OnEnter(() => Get<IGameRepo>().BattleEnded += OnBattleEnded);
            this.OnEnter(() => Output(new GameLogic.Output.EndBattle()));
            this.OnExit(() => Get<IGameRepo>().BattleEnded -= OnBattleEnded);
        }

        private void OnBattleEnded() => Input(new GameLogic.Input.BattleEnded());

        public Type On(in GameLogic.Input.BattleEnded input) => To<ResultPhase>();
    }

    /// <summary>
    /// リザルトフェーズ
    /// </summary>
    public record ResultPhase : GameState
    {
        public ResultPhase()
        {
            this.OnEnter(() =>
            {
                // ボス戦の曲のまま終わっても、結果画面では通常の曲に戻す
                Get<IAppRepo>().PlayBgm(StageTrack);
                Output(new GameLogic.Output.ShowResult());
            });
        }
    }
}
