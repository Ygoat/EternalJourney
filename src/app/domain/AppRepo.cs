namespace EternalJourney.App.Domain;

using System;
using Chickensoft.Sync.Primitives;
using EternalJourney.Cores.Models.Audio;
using EternalJourney.Cores.Models.Launch;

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
    /// 流している BGM
    /// </summary>
    IAutoValue<BgmTrack> Bgm { get; }

    /// <summary>
    /// BGM を切り替える（同じ曲なら流し続ける）
    /// </summary>
    void PlayBgm(BgmTrack track);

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
}


public class AppRepo : IAppRepo
{
    private readonly Random _random = new();
    private LaunchScene? _lastLaunchScene;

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
    public IAutoValue<BgmTrack> Bgm => _bgm;

    private readonly AutoValue<BgmTrack> _bgm = new(BgmTrack.None);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void PlayBgm(BgmTrack track) => _bgm.Value = track;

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
        _bgm.Dispose();
        GC.SuppressFinalize(this);
    }
}
