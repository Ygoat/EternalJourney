namespace EternalJourney.Game.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// ゲームリポジトリインターフェース
/// </summary>
public interface IGameRepo : IDisposable
{
    /// <summary>
    /// 選択済みのステージ
    /// </summary>
    StageId SelectedStage { get; }

    /// <summary>
    /// 選択したステージを保存する
    /// </summary>
    void SetSelectedStage(StageId stage);

    /// <summary>
    /// ステージ選択完了イベント
    /// </summary>
    event Action? StageSelected;

    /// <summary>
    /// ステージ選択完了を通知する
    /// </summary>
    void NotifyStageSelected();

    /// <summary>
    /// 選択済みスキル一覧
    /// </summary>
    IReadOnlyList<SkillType> SelectedSkills { get; }


    /// <summary>
    /// 選択済みスキルを保存する
    /// </summary>
    void SetSelectedSkills(IReadOnlyList<SkillType> skills);

    /// <summary>
    /// 選択済みSPスキル
    /// </summary>
    SpSkillType SelectedSpSkill { get; }

    /// <summary>
    /// 選択済みSPスキルを保存する
    /// </summary>
    void SetSelectedSpSkill(SpSkillType type);

    /// <summary>
    /// SPスキル選択完了イベント
    /// </summary>
    event Action? SpSkillSelected;

    /// <summary>
    /// SPスキル選択完了を通知する
    /// </summary>
    void NotifySpSkillSelected();

    /// <summary>
    /// 選択済みの武器（銃座 0〜3 の順）
    /// </summary>
    IReadOnlyList<WeaponType> SelectedWeapons { get; }

    /// <summary>
    /// 選択した武器を保存する
    /// </summary>
    void SetSelectedWeapons(IReadOnlyList<WeaponType> weapons);

    /// <summary>
    /// 武器選択完了イベント
    /// </summary>
    event Action? WeaponSelected;

    /// <summary>
    /// 武器選択完了を通知する
    /// </summary>
    void NotifyWeaponSelected();

    /// <summary>
    /// 選択済みの指揮官
    /// </summary>
    CrewDefinition SelectedCommander { get; }

    /// <summary>
    /// 選択済みの作業クルー
    /// </summary>
    IReadOnlyList<CrewDefinition> SelectedWorkers { get; }

    /// <summary>
    /// 選択したクルーを保存する
    /// </summary>
    void SetSelectedCrew(CrewDefinition commander, IReadOnlyList<CrewDefinition> workers);

    /// <summary>
    /// クルー選択完了イベント
    /// </summary>
    event Action? CrewSelected;

    /// <summary>
    /// クルー選択完了を通知する
    /// </summary>
    void NotifyCrewSelected();

    /// <summary>
    /// 今の選択を出撃の構成としてまとめる
    /// </summary>
    Loadout ToLoadout();

    /// <summary>
    /// 出撃の構成をまとめて選択済みにする
    /// </summary>
    void ApplyLoadout(Loadout loadout);

    /// <summary>
    /// 選択画面を開いたときに、あらかじめ選んでおく構成（なければ何も選ばずに始める）
    /// </summary>
    Loadout? Draft { get; }

    /// <summary>
    /// あらかじめ選んでおく構成を決める（選択画面を作る前に呼ぶ）
    /// </summary>
    void SetDraft(Loadout? draft);

    /// <summary>
    /// バトルの結果
    /// </summary>
    BattleResult Result { get; }

    /// <summary>
    /// バトルの結果を保存する
    /// </summary>
    void SaveResult(BattleResult result);

    /// <summary>
    /// 自己ベストとの比較（記録し終えるまでは既定値）
    /// </summary>
    RecordOutcome Outcome { get; }

    /// <summary>
    /// 自己ベストとの比較を保存する
    /// </summary>
    void SetOutcome(RecordOutcome outcome);

    /// <summary>
    /// この試合の報酬（持ち帰ったコア・新しく開いたステージ）
    /// </summary>
    BattleReward Reward { get; }

    /// <summary>
    /// 試合の報酬を保存する
    /// </summary>
    void SetReward(BattleReward reward);

    /// <summary>
    /// スキル選択完了イベント
    /// </summary>
    event Action? SkillSelected;

    /// <summary>
    /// スキル選択完了を通知する
    /// </summary>
    void NotifySkillSelected();

    /// <summary>
    /// バトル初期化完了イベント
    /// </summary>
    event Action? BattleInitialized;

    /// <summary>
    /// バトル初期化完了を通知する
    /// </summary>
    void NotifyBattleInitialized();

    /// <summary>
    /// 出撃ムービー終了イベント
    /// </summary>
    event Action? LaunchFinished;

    /// <summary>
    /// 出撃ムービーの終了を通知する
    /// </summary>
    void NotifyLaunchFinished();

    /// <summary>
    /// 不時着ムービー終了イベント
    /// </summary>
    event Action? CrashFinished;

    /// <summary>
    /// 不時着ムービーの終了を通知する
    /// </summary>
    void NotifyCrashFinished();

    /// <summary>
    /// ゲームオーバーイベント
    /// </summary>
    event Action? GameOver;

    /// <summary>
    /// ゲームオーバーを通知する
    /// </summary>
    void NotifyGameOver();

    /// <summary>
    /// バトル終了イベント
    /// </summary>
    event Action? BattleEnded;

    /// <summary>
    /// バトル終了を通知する
    /// </summary>
    void NotifyBattleEnded();

    /// <summary>
    /// 前の画面へ戻るリクエストイベント
    /// </summary>
    event Action? BackRequested;

    /// <summary>
    /// 前の画面へ戻るよう要求する
    /// </summary>
    void RequestBack();
}

/// <summary>
/// ゲームリポジトリクラス
/// </summary>
public class GameRepo : IGameRepo
{
    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public StageId SelectedStage { get; private set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetSelectedStage(StageId stage) => SelectedStage = stage;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? StageSelected;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyStageSelected() => StageSelected?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IReadOnlyList<SkillType> SelectedSkills { get; private set; } = new List<SkillType>();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetSelectedSkills(IReadOnlyList<SkillType> skills) => SelectedSkills = skills;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public SpSkillType SelectedSpSkill { get; private set; } = SpSkillType.Annihilate;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetSelectedSpSkill(SpSkillType type) => SelectedSpSkill = type;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? SpSkillSelected;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifySpSkillSelected() => SpSkillSelected?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IReadOnlyList<WeaponType> SelectedWeapons { get; private set; } = WeaponCatalog.DefaultLoadout;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetSelectedWeapons(IReadOnlyList<WeaponType> weapons) => SelectedWeapons = weapons;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? WeaponSelected;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyWeaponSelected() => WeaponSelected?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public CrewDefinition SelectedCommander { get; private set; } = CrewCatalog.DefaultCommander;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public IReadOnlyList<CrewDefinition> SelectedWorkers { get; private set; } = CrewCatalog.DefaultWorkers;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetSelectedCrew(CrewDefinition commander, IReadOnlyList<CrewDefinition> workers)
    {
        SelectedCommander = commander;
        SelectedWorkers = workers;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? CrewSelected;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyCrewSelected() => CrewSelected?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public Loadout ToLoadout() => new()
    {
        Stage = SelectedStage,
        Skills = SelectedSkills.ToArray(),
        SpSkill = SelectedSpSkill,
        Weapons = SelectedWeapons.ToArray(),
        CommanderId = SelectedCommander.Id,
        WorkerIds = SelectedWorkers.Select(worker => worker.Id).ToArray(),
    };

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void ApplyLoadout(Loadout loadout)
    {
        SelectedStage = loadout.Stage;
        SelectedSkills = loadout.Skills;
        SelectedSpSkill = loadout.SpSkill;
        SelectedWeapons = loadout.Weapons;
        SelectedCommander = CrewCatalog.Commanders.First(crew => crew.Id == loadout.CommanderId);
        SelectedWorkers = loadout.WorkerIds.Select(id => CrewCatalog.Workers.First(crew => crew.Id == id)).ToArray();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public Loadout? Draft { get; private set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetDraft(Loadout? draft) => Draft = draft;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public BattleResult Result { get; private set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SaveResult(BattleResult result) => Result = result;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public RecordOutcome Outcome { get; private set; } = new(false, false, new PlayRecords());

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetOutcome(RecordOutcome outcome) => Outcome = outcome;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public BattleReward Reward { get; private set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetReward(BattleReward reward) => Reward = reward;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? SkillSelected;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifySkillSelected() => SkillSelected?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? BattleInitialized;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyBattleInitialized() => BattleInitialized?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? LaunchFinished;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyLaunchFinished() => LaunchFinished?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? CrashFinished;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyCrashFinished() => CrashFinished?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? GameOver;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyGameOver() => GameOver?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? BattleEnded;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void NotifyBattleEnded() => BattleEnded?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public event Action? BackRequested;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void RequestBack() => BackRequested?.Invoke();

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void Dispose() => GC.SuppressFinalize(this);
}
