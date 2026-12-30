namespace EternalJourney.App;

using Chickensoft.AutoInject;
using Chickensoft.LogicBlocks;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.App.Domain;
using EternalJourney.App.State;
using EternalJourney.Cores.Consts;
using EternalJourney.Cores.Models.Display;
using EternalJourney.Cores.Repositories;
using EternalJourney.Cores.Utils;
using EternalJourney.Game;
using EternalJourney.Menu;
using Godot;

public interface IApp : ICanvasLayer, IProvide<IAppRepo>, IProvide<ISaveRepo>, IProvide<IProgressRepo>, IProvide<ICrewCsvReader>, IProvide<IInstantiator>;

[Meta(typeof(IAutoNode))]
public partial class App : CanvasLayer, IApp
{
    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="what"></param>
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>
    /// ゲーム
    /// </summary>
    public IGame Game { get; set; } = default!;

    /// <summary>
    /// インスタンシエーター
    /// </summary>
    public IInstantiator Instantiator { get; set; } = default!;

    public ICrewCsvReader CrewCsvReader { get; set; } = default!;

    /// <summary>
    /// メニュー画面
    /// </summary>
    [Node]
    public IMenu Menu { get; set; } = default!;

    /// <summary>
    /// スプラッシュ画面
    /// </summary>
    [Node]
    public ISplash Splash { get; set; } = default!;

    /// <summary>
    /// ブランク画面
    /// </summary>
    [Node]
    public IColorRect BlankScreen { get; set; } = default!;

    /// <summary>
    /// ゲームビュー
    /// </summary>
    [Node]
    public ISubViewport GameView { get; set; } = default!;

    /// <summary>
    /// AppRepoプロバイダー
    /// </summary>
    IAppRepo IProvide<IAppRepo>.Value() => AppRepo;

    /// <summary>
    /// セーブデータレポジトリ
    /// </summary>
    public ISaveRepo SaveRepo { get; set; } = default!;

    ISaveRepo IProvide<ISaveRepo>.Value() => SaveRepo;

    /// <summary>
    /// 進み具合レポジトリ
    /// </summary>
    public IProgressRepo ProgressRepo { get; set; } = default!;

    IProgressRepo IProvide<IProgressRepo>.Value() => ProgressRepo;

    /// <summary>
    /// クルーCSVリーダ
    /// </summary>
    ICrewCsvReader IProvide<ICrewCsvReader>.Value() => CrewCsvReader;

    /// <summary>
    /// シーンインスタンス化部品
    /// </summary>
    IInstantiator IProvide<IInstantiator>.Value() => Instantiator;

    /// <summary>
    /// アプリケーションレポジトリ
    /// </summary>
    public IAppRepo AppRepo { get; set; } = default!;

    /// <summary>
    /// アプリケーションロジック
    /// </summary>
    public IAppLogic AppLogic { get; set; } = default!;

    /// <summary>
    /// アプリケーションロジックステートバインド
    /// </summary>
    public LogicBlock.Binding AppBinding { get; set; } = default!;

    /// <summary>
    /// 音量の購読
    /// </summary>
    private Chickensoft.Sync.Primitives.AutoValue<float>.Binding? _volumeBinding;

    /// <summary>
    /// BGM の音量の購読
    /// </summary>
    private Chickensoft.Sync.Primitives.AutoValue<float>.Binding? _bgmVolumeBinding;

    /// <summary>
    /// 効果音の音量の購読
    /// </summary>
    private Chickensoft.Sync.Primitives.AutoValue<float>.Binding? _seVolumeBinding;

    /// <summary>
    /// 画面の大きさの購読
    /// </summary>
    private Chickensoft.Sync.Primitives.AutoValue<WindowSize>.Binding? _windowSizeBinding;

    /// <summary>
    /// 今の画面の大きさ（起動した時は Small）
    /// </summary>
    private WindowSize _windowSize;

    /// <summary>
    /// NodeがReady状態になる前の初期処理
    /// <inheritdoc/>
    /// </summary>
    public void Initialize()
    {
        // 共通部品インスタンス化
        Instantiator = new Instantiator(GetTree());

        // クルーCSVリーダインスタンス化
        CrewCsvReader = new CrewCsvReader();

        // メニュー：デバッグモードゲームスタートシグナル受信時のイベント設定
        Menu.StartDebugGame += OnStartDebugGame;

        // アプリケーションレポジトリインスタンス化
        AppRepo = new AppRepo();
        SaveRepo = new SaveRepo(new SaveStore());
        ProgressRepo = new ProgressRepo(SaveRepo, AppRepo);
        AppRepo.SetMasterVolume(SaveRepo.Settings.MasterVolume);
        AppRepo.SetBgmVolume(SaveRepo.Settings.BgmVolume);
        AppRepo.SetSeVolume(SaveRepo.Settings.SeVolume);
        AppRepo.SetWindowSize(SaveRepo.Settings.WindowSize);

        // アプリケーションロジックインスタンス化
        AppLogic = new AppLogic();

        // アプリケーションレポジトリをアプリケーションロジックに注入
        AppLogic.Set(AppRepo);
        AppLogic.Set(SaveRepo);
        AppLogic.Set(ProgressRepo);

        // 依存性解決
        this.Provide();
    }

    /// <summary>
    /// NodeがReady状態になった時の処理
    /// <inheritdoc/>
    /// </summary>
    public void OnReady()
    {
        AppBinding = AppLogic.Bind();

        AppBinding
            // ShowSplashScreen（スプラッシュ表示）が出力された時の処理
            .OnOutput((in AppLogic.Output.ShowSplashScreen _) =>
            {
                HideMenus();
                BlankScreen.Hide();
                Splash.Show();
            })
            // HideSplashScreen（スプラッシュ非表示）が出力された時の処理
            .OnOutput((in AppLogic.Output.HideSplashScreen _) =>
            {
                AppLogic.Input(new AppLogic.Input.SplashFinished());
            })
            // ShowMainMenu（メインメニュー表示）が出力された時の処理
            .OnOutput((in AppLogic.Output.ShowMainMenu _) =>
            {
                HideMenus();
                Menu.Show();
            })
            // SetupGameScene（ゲームシーンセットアップ）が出力された時の処理
            .OnOutput((in AppLogic.Output.SetupGameScene _) =>
            {
                Game = Instantiator.LoadAndInstantiate<Game>(Const.GAME_NODE_PATH);
            })
            // ShowGame（ゲームシーン表示）が出力された時の処理
            .OnOutput((in AppLogic.Output.ShowGame _) =>
            {
                GameView.AddChildEx(Game);
                HideMenus();
            })
            // RemoveExistingGame（ゲーム終了）が出力された時の処理
            .OnOutput((in AppLogic.Output.RemoveExistingGame _) =>
            {
                Game.QueueFree();
                Game = default!;
            });

        // 全体の音量をオーディオバスへ反映する（0 のときはミュート）
        _volumeBinding = AppRepo.MasterVolume.Bind();
        _volumeBinding.OnValue(volume =>
        {
            SetBusVolume(AudioBus.MASTER, volume);
            SaveRepo.SetSettings(SaveRepo.Settings with { MasterVolume = volume });
        });
        _bgmVolumeBinding = AppRepo.BgmVolume.Bind();
        _bgmVolumeBinding.OnValue(volume =>
        {
            SetBusVolume(AudioBus.BGM, volume);
            SaveRepo.SetSettings(SaveRepo.Settings with { BgmVolume = volume });
        });
        _seVolumeBinding = AppRepo.SeVolume.Bind();
        _seVolumeBinding.OnValue(volume =>
        {
            SetBusVolume(AudioBus.SE, volume);
            SaveRepo.SetSettings(SaveRepo.Settings with { SeVolume = volume });
        });

        _windowSizeBinding = AppRepo.WindowSize.Bind();
        _windowSizeBinding.OnValue(size =>
        {
            ApplyWindowSize(size);
            SaveRepo.SetSettings(SaveRepo.Settings with { WindowSize = size });
        });
        AppRepo.QuitRequested += OnQuitRequested;

        // 初期状態（SplashScreen）開始
        AppLogic.Start<AppState.SplashScreen>();
    }

    /// <summary>
    /// バスの音量を変える（0 のときはミュート）
    /// </summary>
    private static void SetBusVolume(string name, float volume)
    {
        int bus = AudioServer.GetBusIndex(name);
        AudioServer.SetBusMute(bus, volume <= 0f);
        AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Mathf.Max(volume, 0.0001f)));
    }

    /// <summary>
    /// ウィンドウの大きさを変え、画面の中央に置き直す
    /// </summary>
    private void ApplyWindowSize(WindowSize size)
    {
        if (size == _windowSize)
        {
            return;
        }
        _windowSize = size;
        if (size == WindowSize.Fullscreen)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
            return;
        }
        WindowSizeDefinition def = WindowSizes.Get(size);
        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        Rect2I usable = DisplayServer.ScreenGetUsableRect();
        // 保存した後にモニターを替えた場合など、入りきらない大きさは縦横比を保って縮める
        var wanted = new Vector2(def.Width, def.Height);
        float scale = Mathf.Min(1f, Mathf.Min(usable.Size.X / wanted.X, (usable.Size.Y - WindowSizes.TITLE_BAR) / wanted.Y));
        DisplayServer.WindowSetSize((Vector2I)(wanted * scale));
        Vector2I frame = DisplayServer.WindowGetSizeWithDecorations();
        Vector2I border = DisplayServer.WindowGetPosition() - DisplayServer.WindowGetPositionWithDecorations();
        DisplayServer.WindowSetPosition(usable.Position + (usable.Size - frame) / 2 + border);
    }

    /// <summary>
    /// ゲームを終える（保存は OnExitTree で行う）
    /// </summary>
    private void OnQuitRequested() => GetTree().Quit();

    /// <summary>
    /// デバッグモードゲーム開始イベント
    /// </summary>
    public void OnStartDebugGame()
    {
        AppRepo.StartDebugMode();
        AppLogic.Input(new AppLogic.Input.StartGame(GameEntry.SelectLoadout));
    }

    /// <summary>
    /// メニュー非表示
    /// </summary>
    public void HideMenus()
    {
        Splash.Hide();
        Menu.Hide();
    }

    /// <summary>
    /// ノードがツリーから離脱する時の後始末
    /// </summary>
    public void OnExitTree()
    {
        // 終了時に、まだ書き込んでいない設定と、終えた時刻（留守中の報酬に使う）を保存する
        ProgressRepo.Touch();
        SaveRepo.Flush();
        Menu.StartDebugGame -= OnStartDebugGame;
        _volumeBinding?.Dispose();
        _bgmVolumeBinding?.Dispose();
        _seVolumeBinding?.Dispose();
        _windowSizeBinding?.Dispose();
        AppRepo.QuitRequested -= OnQuitRequested;
        AppBinding.Dispose();
        ((System.IDisposable)AppLogic).Dispose();
        ProgressRepo.Dispose();
        AppRepo.Dispose();
        // 次の出撃用に作っておいた画面は、まだツリーに入っていないので自分で解放する
        // （残したまま終了すると、描画の後片付けで強制終了することがある）
        if (Game is not null && !Game.IsInsideTree())
        {
            Game.Free();
            Game = default!;
        }
    }
}
