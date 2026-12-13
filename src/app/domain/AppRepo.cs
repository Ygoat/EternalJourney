namespace EternalJourney.App.Domain;

using System;
using Chickensoft.Sync.Primitives;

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
}


public class AppRepo : IAppRepo
{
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
    public void Dispose()
    {
        _masterVolume.Dispose();
        GC.SuppressFinalize(this);
    }
}
