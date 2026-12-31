namespace EternalJourney.App.Domain;

using System;
using Chickensoft.Sync.Primitives;
using EternalJourney.Cores.Models.Audio;
using EternalJourney.Cores.Models.Display;
using EternalJourney.Cores.Models.Launch;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;

/// <summary>
/// ゲームの始め方
/// </summary>
public enum GameEntry
{
    /// <summary>
    /// 選択画面から始める
    /// </summary>
    SelectLoadout,

    /// <summary>
    /// 前回の構成のまま、すぐに出撃する
    /// </summary>
    LastLoadout,
}

/// <summary>
/// アプリケーションレポジトリインターフェース
/// </summary>
public interface IAppRepo : IDisposable
{
    /// <summary>
    /// ゲーム開始イベント
    /// </summary>
    event Action? GameEntered;

    /// <summary>
    /// スプラッシュ画面スキップイベント
    /// </summary>
    event Action? SplashScreenSkipped;

    /// <summary>
    /// メインメニュー開始イベント
    /// </summary>
    event Action? MainMenuEntered;

    /// <summary>
    /// メニューへ戻るリクエストイベント
    /// </summary>
    event Action? GoToMenuRequested;

    /// <summary>
    /// スプラッシュ画面スキップイベントファンクション
    /// </summary>

    void SkipSplashScreen();

    /// <summary>
    /// ゲーム開始イベントファンクション
    /// </summary>
    void OnEnterGame();

    /// <summary>
    /// メインメニュー開始イベントファンクション
    /// </summary>
    void OnMainMenuEntered();

    /// <summary>
    /// メニューへ戻るリクエストイベントファンクション
    /// </summary>
    void RequestGoToMenu();

    /// <summary>
    /// デバッグモード状態
    /// </summary>
    bool IsDebugMode { get; }

    /// <summary>
    /// デバッグモードを開始する
    /// </summary>
    void StartDebugMode();

    /// <summary>
    /// 全体の音量（0〜1）
    /// </summary>
    IAutoValue<float> MasterVolume { get; }

    /// <summary>
    /// 全体の音量を変える（0〜1 に収める）
    /// </summary>
    void SetMasterVolume(float volume);

    /// <summary>
    /// BGM の音量（0〜1）
    /// </summary>
    IAutoValue<float> BgmVolume { get; }

    /// <summary>
    /// BGM の音量を変える（0〜1 に収める）
    /// </summary>
    void SetBgmVolume(float volume);

    /// <summary>
    /// 効果音の音量（0〜1）
    /// </summary>
    IAutoValue<float> SeVolume { get; }

    /// <summary>
    /// 効果音の音量を変える（0〜1 に収める）
    /// </summary>
    void SetSeVolume(float volume);

    /// <summary>
    /// 画面の大きさ
    /// </summary>
    IAutoValue<WindowSize> WindowSize { get; }

    /// <summary>
    /// 画面の大きさを変える
    /// </summary>
    void SetWindowSize(WindowSize size);

    /// <summary>
    /// ゲームを終える要求イベント
    /// </summary>
    event Action? QuitRequested;

    /// <summary>
    /// ゲームを終えるよう要求する
    /// </summary>
    void RequestQuit();

    /// <summary>
    /// 流している BGM
    /// </summary>
    IAutoValue<BgmTrack> Bgm { get; }

    /// <summary>
    /// BGM を切り替える（同じ曲なら流し続ける）
    /// </summary>
    void PlayBgm(BgmTrack track);

    /// <summary>
    /// 背景に出しているステージ
    /// </summary>
    IAutoValue<StageId> Stage { get; }

    /// <summary>
    /// 背景のステージを切り替える
    /// </summary>
    void SetStage(StageId stage);

    /// <summary>
    /// これから始めるゲームの始め方
    /// </summary>
    GameEntry Entry { get; }

    /// <summary>
    /// ゲームの始め方を決める
    /// </summary>
    void SetEntry(GameEntry entry);

    /// <summary>
    /// ゲームをやり直す要求イベント
    /// </summary>
    event Action<GameEntry>? GameRestartRequested;

    /// <summary>
    /// タイトルへ戻らずにゲームをやり直すよう要求する
    /// </summary>
    void RequestRestartGame(GameEntry entry);

    /// <summary>
    /// 次に流す出撃ムービーをランダムに決める（直前と同じものは選ばない）
    /// </summary>
    LaunchScene NextLaunchScene();

    /// <summary>
    /// 不時着する場所を、ステージの近くの惑星からランダムに決める（直前と同じ場所は選ばない）
    /// </summary>
    CrashSite NextCrashSite(StageId stage);

    /// <summary>
    /// 格納庫を開く要求イベント
    /// </summary>
    event Action? HangarRequested;

    /// <summary>
    /// 格納庫を開くよう要求する（今の画面の上に重ねて開く）
    /// </summary>
    void RequestHangar();

    /// <summary>
    /// 図鑑（と実績）を開く要求イベント
    /// </summary>
    event Action? CodexRequested;

    /// <summary>
    /// 図鑑（と実績）を開くよう要求する（今の画面の上に重ねて開く）
    /// </summary>
    void RequestCodex();

    /// <summary>
    /// オプション画面を開くよう求められた時に発火するイベント
    /// </summary>
    event Action? OptionsRequested;

    /// <summary>
    /// オプション画面を開く
    /// </summary>
    void RequestOptions();

    /// <summary>
    /// ビルドの編成を開く要求イベント（枠の番号つき）
    /// </summary>
    event Action<int>? BuildEditRequested;

    /// <summary>
    /// 枠に入れるビルドの編成を開くよう要求する（今の画面の上に重ねて開く）
    /// </summary>
    void RequestBuildEdit(int slot);

    /// <summary>
    /// 出撃前のビルド選びを開くよう求められた時に発火するイベント
    /// </summary>
    event Action? BriefingRequested;

    /// <summary>
    /// 出撃前のビルド選びを開く
    /// </summary>
    void RequestBriefing();

    /// <summary>
    /// 出撃（始め方つき）を求められた時に発火するイベント
    /// </summary>
    event Action<GameEntry>? LaunchRequested;

    /// <summary>
    /// 画面の切り替えの演出を求められた時に発火するイベント（隠し方と、隠れたら行うこと）
    /// </summary>
    event Action<ScreenCover, Action>? TransitionRequested;

    /// <summary>
    /// 画面を隠し、隠れている間に中身を入れ替えてから開く。
    /// 前の切り替えで画面が隠れきるまでに求めた分は捨てられる。演出する画面がなければ、すぐに入れ替える
    /// </summary>
    /// <param name="cover">隠し方</param>
    /// <param name="covered">隠れたら行うこと</param>
    void PlayTransition(ScreenCover cover, Action covered);

    /// <summary>
    /// 出撃を求める（前回の構成のまま出るか、選択画面から始めるかを添える）
    /// </summary>
    void RequestLaunch(GameEntry entry);

    /// <summary>
    /// 格納庫を閉じたイベント
    /// </summary>
    event Action? HangarClosed;

    /// <summary>
    /// 格納庫を閉じたことを通知する
    /// </summary>
    void NotifyHangarClosed();

    /// <summary>
    /// デバッグモードで最後に出撃した構成（セーブには残さない。タイトルへ戻ると消える）
    /// </summary>
    Loadout? DebugLoadout { get; }

    /// <summary>
    /// デバッグモードの構成を覚えておく
    /// </summary>
    void SetDebugLoadout(Loadout loadout);
}


public class AppRepo : IAppRepo
{
    private readonly Random _random = new();
    private LaunchScene? _lastLaunchScene;
    private CrashSite? _lastCrashSite;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public LaunchScene NextLaunchScene()
    {
        LaunchScene next = LaunchScenePicker.Pick(_random, _lastLaunchScene);
        _lastLaunchScene = next;
        return next;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public CrashSite NextCrashSite(StageId stage)
    {
        CrashSite next = CrashCatalog.Pick(_random, stage, _lastCrashSite);
        _lastCrashSite = next;
        return next;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? HangarRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestHangar() => HangarRequested?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? CodexRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestCodex() => CodexRequested?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? OptionsRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestOptions() => OptionsRequested?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<int>? BuildEditRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestBuildEdit(int slot) => BuildEditRequested?.Invoke(slot);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? BriefingRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestBriefing() => BriefingRequested?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<GameEntry>? LaunchRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestLaunch(GameEntry entry) => LaunchRequested?.Invoke(entry);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<ScreenCover, Action>? TransitionRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void PlayTransition(ScreenCover cover, Action covered)
    {
        if (TransitionRequested is null)
        {
            covered();
            return;
        }
        TransitionRequested(cover, covered);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? HangarClosed;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyHangarClosed() => HangarClosed?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public Loadout? DebugLoadout { get; private set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetDebugLoadout(Loadout loadout) => DebugLoadout = loadout;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? GameEntered;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? SplashScreenSkipped;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? MainMenuEntered;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? GoToMenuRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SkipSplashScreen()
    {
        SplashScreenSkipped?.Invoke();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void OnMainMenuEntered()
    {
        // デバッグモードはタイトルへ戻るまで（残すと、その後の通常プレイが記録されない）
        IsDebugMode = false;
        DebugLoadout = null;
        MainMenuEntered?.Invoke();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void OnEnterGame()
    {
        GameEntered?.Invoke();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public bool IsDebugMode { get; private set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void StartDebugMode() => IsDebugMode = true;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestGoToMenu()
    {
        GoToMenuRequested?.Invoke();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<float> MasterVolume => _masterVolume;

    private readonly AutoValue<float> _masterVolume = new(DEFAULT_VOLUME);

    /// <summary>
    /// 起動時の音量
    /// </summary>
    public const float DEFAULT_VOLUME = 0.8f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetMasterVolume(float volume) => _masterVolume.Value = Math.Clamp(volume, 0f, 1f);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<float> BgmVolume => _bgmVolume;

    private readonly AutoValue<float> _bgmVolume = new(DEFAULT_VOLUME);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetBgmVolume(float volume) => _bgmVolume.Value = Math.Clamp(volume, 0f, 1f);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<float> SeVolume => _seVolume;

    private readonly AutoValue<float> _seVolume = new(1f);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetSeVolume(float volume) => _seVolume.Value = Math.Clamp(volume, 0f, 1f);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<WindowSize> WindowSize => _windowSize;

    private readonly AutoValue<WindowSize> _windowSize = new(default);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetWindowSize(WindowSize size) => _windowSize.Value = size;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? QuitRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestQuit() => QuitRequested?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<BgmTrack> Bgm => _bgm;

    private readonly AutoValue<BgmTrack> _bgm = new(BgmTrack.None);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void PlayBgm(BgmTrack track) => _bgm.Value = track;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IAutoValue<StageId> Stage => _stage;

    private readonly AutoValue<StageId> _stage = new(StageId.Asteroid);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetStage(StageId stage) => _stage.Value = stage;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public GameEntry Entry { get; private set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetEntry(GameEntry entry) => Entry = entry;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action<GameEntry>? GameRestartRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestRestartGame(GameEntry entry) => GameRestartRequested?.Invoke(entry);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void Dispose()
    {
        _masterVolume.Dispose();
        _bgmVolume.Dispose();
        _seVolume.Dispose();
        _windowSize.Dispose();
        _bgm.Dispose();
        _stage.Dispose();
        GC.SuppressFinalize(this);
    }
}
