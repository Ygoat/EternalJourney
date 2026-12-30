namespace EternalJourney.Game;

using Chickensoft.AutoInject;
using Chickensoft.LogicBlocks;
using Chickensoft.Collections;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.App.Domain;
using EternalJourney.Battle;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Navigators;
using EternalJourney.Cores.Repositories;
using EternalJourney.Game.Domain;
using EternalJourney.Game.State;
using EternalJourney.LaunchMovie;
using EternalJourney.Navigator;
using EternalJourney.Result;
using EternalJourney.SelectSkill;
using EternalJourney.SelectUI;
using Godot;


/// <summary>
/// ゲームインターフェース
/// </summary>
public interface IGame : INode2D, IProvide<EntityTable<int>>, IProvide<IBattleRepo>, IProvide<IGameRepo>
{
}

/// <summary>
/// ゲームクラス
/// </summary>
[Meta(typeof(IAutoNode))] // 子Nodeへ親Nodeの値をDIするために必要なミックスイン
public partial class Game : Node2D, IGame
{
    // 子Nodeへ親Nodeの値をDIするために必要
    public override void _Notification(int what) => this.Notify(what);

    public EntityTable<int> EntityTable { get; set; } = new EntityTable<int>();
    EntityTable<int> IProvide<EntityTable<int>>.Value() => EntityTable;

    /// <summary>
    /// IBattleRepo を子ノード配下へ再提供
    /// </summary>
    IBattleRepo IProvide<IBattleRepo>.Value() => Battle.BattleRepo;

    /// <summary>
    /// ゲームリポジトリ
    /// </summary>
    public IGameRepo GameRepo { get; set; } = default!;

    /// <summary>
    /// IGameRepo を子ノード配下へ提供
    /// </summary>
    IGameRepo IProvide<IGameRepo>.Value() => GameRepo;

    /// <summary>
    /// ステージ選択
    /// </summary>
    [Node]
    public ISelectStageUI SelectStage { get; set; } = default!;

    /// <summary>
    /// スキル選択
    /// </summary>
    [Node]
    public ISelectSkill SelectSkill { get; set; } = default!;

    /// <summary>
    /// SPスキル選択
    /// </summary>
    [Node]
    public ISelectSpSkillUI SelectSpSkill { get; set; } = default!;

    /// <summary>
    /// 武器選択
    /// </summary>
    [Node]
    public ISelectWeaponUI SelectWeapon { get; set; } = default!;

    /// <summary>
    /// クルー選択
    /// </summary>
    [Node]
    public ISelectCrewUI SelectCrew { get; set; } = default!;

    /// <summary>
    /// 選択画面で案内する指揮官用AI
    /// </summary>
    [Node]
    public INavigatorGuide NavigatorGuide { get; set; } = default!;

    /// <summary>
    /// バトル
    /// </summary>
    [Node]
    public IBattle Battle { get; set; } = default!;

    /// <summary>
    /// 出撃ムービー
    /// </summary>
    [Node]
    public ILaunchMovie LaunchMovie { get; set; } = default!;

    /// <summary>
    /// リザルト
    /// </summary>
    [Node]
    public IResult Result { get; set; } = default!;

    /// <summary>
    /// ゲームロジック
    /// </summary>
    public IGameLogic GameLogic { get; set; } = default!;

    /// <summary>
    /// ゲームロジックバインド
    /// </summary>
    public LogicBlock.Binding GameBinding { get; set; } = default!;

    [Dependency]
    private ICrewCsvReader crewCsvReader => this.DependOn<ICrewCsvReader>(() => new CrewCsvReader());

    /// <summary>
    /// アプリケーションリポジトリ（タイトルへ戻る要求に使う）
    /// </summary>
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    /// <summary>
    /// セーブデータリポジトリ（構成・記録の保存に使う）
    /// </summary>
    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());

    /// <summary>
    /// 進み具合リポジトリ
    /// </summary>
    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));

    public void Setup()
    {
        GameRepo = new GameRepo();
        GameLogic = new GameLogic();
        GameLogic.Set(GameRepo);
        GameBinding = GameLogic.Bind();
    }

    public void OnResolved()
    {
        // Provide()を呼び出して依存関係を提供
        this.Provide();

        GameLogic.Set(AppRepo);
        GameLogic.Set(SaveRepo);
        GameLogic.Set(ProgressRepo);

        GameBinding
            .OnOutput((in GameLogic.Output.ShowSelectStage _) =>
            {
                Battle.ProcessMode = ProcessModeEnum.Disabled;
                Battle.Hide();
                ShowOnlySelect(SelectStage, NavigatorGuidance.Stage);
            })
            .OnOutput((in GameLogic.Output.ShowSelectSkill _) => ShowOnlySelect(SelectSkill, NavigatorGuidance.Skill))
            .OnOutput((in GameLogic.Output.ShowSelectSpSkill _) => ShowOnlySelect(SelectSpSkill, NavigatorGuidance.SpSkill))
            .OnOutput((in GameLogic.Output.ShowSelectWeapon _) => ShowOnlySelect(SelectWeapon, NavigatorGuidance.Weapon))
            .OnOutput((in GameLogic.Output.ShowSelectCrew _) => ShowOnlySelect(SelectCrew, NavigatorGuidance.Crew))
            .OnOutput((in GameLogic.Output.InitializeBattle output) =>
            {
                Battle.Initialize(output.Stage);
                GameRepo.NotifyBattleInitialized();
            })
            .OnOutput((in GameLogic.Output.PlayLaunchMovie output) =>
            {
                Battle.ProcessMode = ProcessModeEnum.Disabled;
                Battle.Hide();
                SelectStage.Hide();
                SelectSkill.Hide();
                SelectSpSkill.Hide();
                SelectWeapon.Hide();
                SelectCrew.Hide();
                NavigatorGuide.Dismiss();
                LaunchMovie.Play(output.Scene);
            })
            .OnOutput((in GameLogic.Output.PlayCrashMovie output) =>
            {
                Battle.Hide();
                CallDeferred(nameof(StopBattle));
                LaunchMovie.Play(output.Scene);
            })
            .OnOutput((in GameLogic.Output.StartBattle _) =>
            {
                Battle.ProcessMode = ProcessModeEnum.Inherit;
                Battle.Show();
                Battle.StartBattle();
            })
            .OnOutput((in GameLogic.Output.EndBattle _) =>
            {
                // 隠したバトルが裏で動き続けないように止める（研究が始まって結果画面が止まるのも防ぐ）
                Battle.Hide();
                // 船の被弾（物理の処理中）から呼ばれるので、停止はフレームの終わりに行う
                CallDeferred(nameof(StopBattle));
                GameRepo.NotifyBattleEnded();
            })
            .OnOutput((in GameLogic.Output.ShowResult _) =>
            {
                Result.Show();
            });

        GameLogic.Start<GameState.Booting>();
        GameLogic.Input(new GameLogic.Input.Begin());
    }

    private void StopBattle() => Battle.ProcessMode = ProcessModeEnum.Disabled;

    /// <summary>
    /// 選択画面のうち指定したものだけを表示し、案内を付ける（戻る操作でも前の画面が残らないようにする）
    /// </summary>
    private void ShowOnlySelect(ICanvasItem target, NavigatorGuidance guidance)
    {
        foreach (ICanvasItem screen in new ICanvasItem[] { SelectStage, SelectSkill, SelectSpSkill, SelectWeapon, SelectCrew })
        {
            screen.Visible = screen == target;
        }
        NavigatorGuide.Guide(guidance);
    }

    public void OnExitTree()
    {
        GameBinding.Dispose();
        ((System.IDisposable)GameLogic).Dispose();
        GameRepo.Dispose();
    }
}
