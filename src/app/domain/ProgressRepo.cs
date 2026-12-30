namespace EternalJourney.App.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Sync.Primitives;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 進み具合レポジトリインターフェース（コア・解放・恒久強化・留守中の報酬）
/// </summary>
public interface IProgressRepo : IDisposable
{
    /// <summary>
    /// 進み具合
    /// </summary>
    IAutoValue<ProgressData> Progress { get; }

    /// <summary>
    /// 出撃の構成に選べるか（デバッグモードでは何でも選べる）
    /// </summary>
    bool CanUse(string id);

    /// <summary>
    /// 出撃できるステージか（デバッグモードではどこでも行ける）
    /// </summary>
    bool CanEnter(StageId stage);

    /// <summary>
    /// 解放または強化を1つ買う（コアが足りない・もう買えないときは何もしない）
    /// </summary>
    /// <returns>買えたか</returns>
    bool TryBuy(string id);

    /// <summary>
    /// 構成に入っているものを、持っているコアでまんべんなく強化する（デバッグモードでは何もしない）
    /// </summary>
    /// <returns>強化した内容</returns>
    QuickUpgradePlan ApplyQuickUpgrade(Loadout loadout);

    /// <summary>
    /// 乗っている船
    /// </summary>
    ShipDefinition Ship { get; }

    /// <summary>
    /// 船を乗り換える（持っていない船には乗れない）
    /// </summary>
    void SelectShip(ShipType type);

    /// <summary>
    /// 船に積んだ武器の威力の倍率（武器ごとの調整と強化レベル）
    /// </summary>
    float WeaponAtkMultiplier(WeaponType type);

    /// <summary>
    /// 訓練の成果を反映したクルー
    /// </summary>
    CrewDefinition Trained(CrewDefinition crew);

    /// <summary>
    /// 試合の戦果に応じたコアを加え、ボスを倒していれば次のステージを開く（デバッグモードでは何も加えない）
    /// </summary>
    /// <returns>加えたもの</returns>
    BattleReward AddBattle(BattleResult result);

    /// <summary>
    /// まだ受け取っていない留守中の報酬（なければ null）
    /// </summary>
    OfflineReward? PendingOffline { get; }

    /// <summary>
    /// 留守中の報酬を受け取る
    /// </summary>
    void ClaimOffline();

    /// <summary>
    /// 今の時刻を「最後に遊んでいた時刻」として残す
    /// </summary>
    void Touch();

    /// <summary>
    /// 実績の進み
    /// </summary>
    AchievementState StateOf(AchievementDefinition achievement);

    /// <summary>
    /// 達成したが、まだ報酬を受け取っていない実績
    /// </summary>
    IReadOnlyList<AchievementDefinition> ClaimableAchievements { get; }

    /// <summary>
    /// 達成した実績の報酬をまとめて受け取る
    /// </summary>
    /// <returns>加えたコア（なければ 0）</returns>
    int ClaimAchievements();

    /// <summary>
    /// 記録・構成・進み具合をすべて消して、初めて遊ぶ状態に戻す（音量などの設定は残す）
    /// </summary>
    void EraseAll();
}

/// <summary>
/// 進み具合レポジトリ
/// </summary>
public class ProgressRepo : IProgressRepo
{
    private readonly ISaveRepo _saveRepo;
    private readonly IAppRepo _appRepo;
    private readonly TimeProvider _clock;
    private readonly AutoValue<ProgressData> _progress;

    /// <param name="saveRepo">保存先</param>
    /// <param name="appRepo">デバッグモードかどうかを見る</param>
    /// <param name="clock">時計（null なら実際の時刻）</param>
    public ProgressRepo(ISaveRepo saveRepo, IAppRepo appRepo, TimeProvider? clock = null)
    {
        _saveRepo = saveRepo;
        _appRepo = appRepo;
        _clock = clock ?? TimeProvider.System;
        _progress = new AutoValue<ProgressData>(saveRepo.Progress);
        PendingOffline = CoreReward.ForAway(Data.LastSeen, _clock.GetUtcNow(), Data.EarnRate);
        _achieved = Achieved(Data);
    }

    /// <summary>
    /// 達成済みの実績（試合の前と比べて、新しく達成したものを見つける）
    /// </summary>
    private AchievementDefinition[] _achieved;

    private AchievementDefinition[] Achieved(ProgressData data) =>
        AchievementCatalog.All.Where(achievement => achievement.IsDone(_saveRepo.Records, data)).ToArray();

    public AchievementState StateOf(AchievementDefinition achievement)
    {
        long current = achievement.Current(_saveRepo.Records, Data);
        return new AchievementState(
            Math.Min(current, achievement.Goal), current >= achievement.Goal, Data.Claimed.Contains(achievement.Id));
    }

    public IReadOnlyList<AchievementDefinition> ClaimableAchievements =>
        Achieved(Data).Where(achievement => !Data.Claimed.Contains(achievement.Id)).ToArray();

    public int ClaimAchievements()
    {
        IReadOnlyList<AchievementDefinition> claimable = ClaimableAchievements;
        int cores = claimable.Sum(achievement => achievement.Cores);
        if (claimable.Count > 0)
        {
            Update(Data with
            {
                Cores = Data.Cores + cores,
                Claimed = Data.Claimed.Concat(claimable.Select(achievement => achievement.Id)).ToArray(),
            });
        }
        return cores;
    }

    public IAutoValue<ProgressData> Progress => _progress;

    private ProgressData Data => _progress.Value;

    public bool CanUse(string id) => _appRepo.IsDebugMode || Data.IsUnlocked(id);

    public bool CanEnter(StageId stage) => _appRepo.IsDebugMode || Data.IsOpen(stage);

    public bool TryBuy(string id)
    {
        if (!Data.CanBuy(id))
        {
            return false;
        }
        Update(Data.Buy(id));
        return true;
    }

    public QuickUpgradePlan ApplyQuickUpgrade(Loadout loadout)
    {
        if (_appRepo.IsDebugMode)
        {
            return new QuickUpgradePlan(Data, 0, Array.Empty<UpgradeStep>());
        }
        QuickUpgradePlan plan = QuickUpgrade.Plan(Data, loadout);
        if (plan.HasSteps)
        {
            Update(plan.After);
        }
        return plan;
    }

    public ShipDefinition Ship => ShipCatalog.Get(Data.Ship);

    public void SelectShip(ShipType type)
    {
        if (Data.Ship != type && Data.IsUnlocked(ProgressCatalog.IdOf(type)))
        {
            Update(Data with { Ship = type });
        }
    }

    public float WeaponAtkMultiplier(WeaponType type) =>
        WeaponCatalog.MountMultiplier(WeaponCatalog.Get(type), Data.LevelOf(ProgressCatalog.IdOf(type)));

    public CrewDefinition Trained(CrewDefinition crew) =>
        crew.Trained(Data.LevelOf(ProgressCatalog.IdOfCrew(crew.Id)));

    public BattleReward AddBattle(BattleResult result)
    {
        if (_appRepo.IsDebugMode)
        {
            return default;
        }
        int cores = CoreReward.ForBattle(result);
        ProgressData found = result.Findings is null ? Data : Data.Discover(result.Findings);
        ProgressData cleared = result.Bosses > 0 ? found.Clear(result.Stage) : found;
        StageDefinition? next = StageCatalog.Next(result.Stage);
        StageDefinition? opened = next is not null && cleared.IsOpen(next.Id) && !Data.IsOpen(next.Id) ? next : null;
        AchievementDefinition[] before = _achieved;
        Update(Seen(cleared) with
        {
            Cores = Data.Cores + cores,
            EarnRate = CoreReward.NextEarnRate(Data.EarnRate, cores, result.TimeSeconds),
        });
        return new BattleReward(cores, opened, _achieved.Except(before).ToArray());
    }

    public OfflineReward? PendingOffline { get; private set; }

    public void ClaimOffline()
    {
        if (PendingOffline is not OfflineReward reward)
        {
            return;
        }
        PendingOffline = null;
        Update(Seen(Data) with { Cores = Data.Cores + reward.Cores });
    }

    public void Touch() => Update(Seen(Data));

    /// <summary>
    /// 留守中の報酬を受け取る前に終了しても失わないよう、受け取るまでは時刻を進めない
    /// </summary>
    private ProgressData Seen(ProgressData data) =>
        PendingOffline is null ? data with { LastSeen = _clock.GetUtcNow() } : data;

    public void EraseAll()
    {
        PendingOffline = null;
        _saveRepo.Erase();
        _achieved = Achieved(_saveRepo.Progress);
        _progress.Value = _saveRepo.Progress;
    }

    private void Update(ProgressData data)
    {
        _achieved = Achieved(data);
        _progress.Value = data;
        _saveRepo.SetProgress(data);
    }

    public void Dispose()
    {
        _progress.Dispose();
        GC.SuppressFinalize(this);
    }
}
