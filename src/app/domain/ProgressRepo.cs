namespace EternalJourney.App.Domain;

using System;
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

    public ShipDefinition Ship => ShipCatalog.Get(Data.Ship);

    public void SelectShip(ShipType type)
    {
        if (Data.Ship != type && Data.IsUnlocked(ProgressCatalog.IdOf(type)))
        {
            Update(Data with { Ship = type });
        }
    }

    public float WeaponAtkMultiplier(WeaponType type) =>
        WeaponCatalog.Get(type).AtkMultiplier
        * (1f + ProgressCatalog.WEAPON_ATK_PER_LEVEL * Data.LevelOf(ProgressCatalog.IdOf(type)));

    public CrewDefinition Trained(CrewDefinition crew) =>
        crew.Trained(Data.LevelOf(ProgressCatalog.IdOfCrew(crew.Id)));

    public BattleReward AddBattle(BattleResult result)
    {
        if (_appRepo.IsDebugMode)
        {
            return default;
        }
        int cores = CoreReward.ForBattle(result);
        ProgressData cleared = result.Bosses > 0 ? Data.Clear(result.Stage) : Data;
        StageDefinition? next = StageCatalog.Next(result.Stage);
        StageDefinition? opened = next is not null && cleared.IsOpen(next.Id) && !Data.IsOpen(next.Id) ? next : null;
        Update(Seen(cleared) with
        {
            Cores = Data.Cores + cores,
            EarnRate = CoreReward.NextEarnRate(Data.EarnRate, cores, result.TimeSeconds),
        });
        return new BattleReward(cores, opened);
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

    private void Update(ProgressData data)
    {
        _progress.Value = data;
        _saveRepo.SetProgress(data);
    }

    public void Dispose()
    {
        _progress.Dispose();
        GC.SuppressFinalize(this);
    }
}
