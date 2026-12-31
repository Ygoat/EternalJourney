namespace EternalJourney.App.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Display;
using EternalJourney.Cores.Models.Launch;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Repositories;

/// <summary>
/// セーブデータレポジトリインターフェース（設定・前回の構成・記録・進み具合）
/// </summary>
public interface ISaveRepo
{
    /// <summary>
    /// 設定
    /// </summary>
    PlaySettings Settings { get; }

    /// <summary>
    /// 前回の出撃の構成（まだない・使えない場合は null）
    /// </summary>
    Loadout? Loadout { get; }

    /// <summary>
    /// 保存しておくビルド（いつも BuildSlots.COUNT 個。空の枠は null）
    /// </summary>
    IReadOnlyList<Loadout?> Builds { get; }

    /// <summary>
    /// ビルドを枠に保存する（null なら枠を空ける）
    /// </summary>
    void SetBuild(int slot, Loadout? build);

    /// <summary>
    /// ビルドの枠の中身が変わったイベント
    /// </summary>
    event Action? BuildsChanged;

    /// <summary>
    /// 不時着している場所（撃墜された後、次に飛び立つまで。それ以外は null）
    /// </summary>
    CrashSite? CrashSite { get; }

    /// <summary>
    /// 不時着している場所を保存する（飛び立ったら null にする）
    /// </summary>
    void SetCrashSite(CrashSite? site);

    /// <summary>
    /// 自己ベストと累計の記録
    /// </summary>
    PlayRecords Records { get; }

    /// <summary>
    /// 最近のバトルの戦歴（新しい順。BattleHistory.MAX 件まで）
    /// </summary>
    IReadOnlyList<BattleRecord> History { get; }

    /// <summary>
    /// 進み具合（値段や解放のルールは IProgressRepo が持つ）
    /// </summary>
    ProgressData Progress { get; }

    /// <summary>
    /// 進み具合を保存する
    /// </summary>
    void SetProgress(ProgressData progress);

    /// <summary>
    /// 設定を変える（ファイルへの書き込みは Flush まで待つ。スライダーを動かすたびに書かないため）
    /// </summary>
    void SetSettings(PlaySettings settings);

    /// <summary>
    /// 出撃の構成を保存する
    /// </summary>
    void SetLoadout(Loadout loadout);

    /// <summary>
    /// バトルの結果を記録と戦歴に足して保存する
    /// </summary>
    RecordOutcome RecordBattle(BattleResult result);

    /// <summary>
    /// まだ書き込んでいない変更があれば書き込む
    /// </summary>
    void Flush();

    /// <summary>
    /// 設定のほかをすべて消す（控えのファイルからも戻せなくする）
    /// </summary>
    void Erase();
}

/// <summary>
/// セーブデータレポジトリ
/// </summary>
public class SaveRepo : ISaveRepo
{
    private readonly ISaveStore? _store;

    private SaveData _data;

    private bool _dirty;

    /// <param name="store">読み書き先（null ならファイルに保存しない。シーン単体の実行・テスト用）</param>
    public SaveRepo(ISaveStore? store = null)
    {
        _store = store;
        _data = Sanitize(store?.Load());
    }

    public PlaySettings Settings => _data.Settings;

    public Loadout? Loadout => _data.Loadout;

    public IReadOnlyList<Loadout?> Builds => _data.Builds;

    public event Action? BuildsChanged;

    public void SetBuild(int slot, Loadout? build)
    {
        _data = _data with { Builds = _data.Builds.With(slot, build) };
        Write();
        BuildsChanged?.Invoke();
    }

    public CrashSite? CrashSite => _data.CrashSite;

    public void SetCrashSite(CrashSite? site)
    {
        if (site == _data.CrashSite)
        {
            return;
        }
        _data = _data with { CrashSite = site };
        Write();
    }

    public PlayRecords Records => _data.Records;

    public IReadOnlyList<BattleRecord> History => _data.History;

    public ProgressData Progress => _data.Progress;

    public void SetProgress(ProgressData progress)
    {
        _data = _data with { Progress = progress };
        Write();
    }

    public void SetSettings(PlaySettings settings)
    {
        if (settings == _data.Settings)
        {
            return;
        }
        _data = _data with { Settings = settings };
        _dirty = true;
    }

    public void SetLoadout(Loadout loadout)
    {
        _data = _data with { Loadout = loadout };
        Write();
    }

    public RecordOutcome RecordBattle(BattleResult result)
    {
        PlayRecords before = _data.Records;
        _data = _data with
        {
            Records = before.Add(result),
            History = _data.History.With(BattleRecord.Of(result, _data.Loadout, DateTimeOffset.Now)),
        };
        Write();
        return new RecordOutcome(
            result.Score > before.BestScore,
            result.TimeSeconds > before.BestTimeSeconds,
            _data.Records);
    }

    public void Flush()
    {
        if (_dirty)
        {
            Write();
        }
    }

    public void Erase()
    {
        _data = new SaveData { Settings = _data.Settings };
        _store?.Delete();
        Write();
        BuildsChanged?.Invoke();
    }

    private void Write()
    {
        _dirty = false;
        _store?.Save(_data);
    }

    /// <summary>
    /// 欠けた項目を既定値で補い、使えない構成は捨てる。古い版のセーブには進み具合を作る
    /// </summary>
    private static SaveData Sanitize(SaveData? data)
    {
        if (data is null)
        {
            return new SaveData();
        }
        PlaySettings settings = data.Settings ?? new PlaySettings();
        PlayRecords records = data.Records ?? new PlayRecords();
        bool oldSkills = data.Version < SaveData.SKILL_VERSION;
        Loadout? loadout = oldSkills ? LegacySkills.Refill(data.Loadout) : data.Loadout;
        loadout = loadout?.IsValid() == true ? loadout : null;
        IReadOnlyList<Loadout?>? builds = oldSkills ? data.Builds?.Select(LegacySkills.Refill).ToArray() : data.Builds;
        ProgressData progress = data.Version < SaveData.PROGRESS_VERSION
            ? ProgressData.FromOldSave(records, loadout)
            : data.Progress ?? new ProgressData();
        if (oldSkills && data.Version >= SaveData.PROGRESS_VERSION)
        {
            progress = LegacySkills.MigrateUnlocks(progress);
        }
        progress = progress.Sanitize();
        if (records.TotalBosses > 0)
        {
            // ステージがなかった頃のボスは、最初のステージのボスとして数える
            progress = progress.Clear(StageId.Asteroid);
        }
        return data with
        {
            Version = SaveData.CURRENT_VERSION,
            Settings = settings with
            {
                MasterVolume = Math.Clamp(settings.MasterVolume, 0f, 1f),
                BgmVolume = Math.Clamp(settings.BgmVolume, 0f, 1f),
                SeVolume = Math.Clamp(settings.SeVolume, 0f, 1f),
                ResearchPolicy = Enum.IsDefined(settings.ResearchPolicy) ? settings.ResearchPolicy : ResearchPolicy.Balanced,
                WindowSize = Enum.IsDefined(settings.WindowSize) ? settings.WindowSize : WindowSize.Small,
            },
            Records = records,
            History = BattleHistory.Sanitize(data.History),
            Loadout = loadout,
            Builds = BuildSlots.Sanitize(builds),
            CrashSite = data.CrashSite is CrashSite site && Enum.IsDefined(site) ? site : null,
            Progress = progress,
        };
    }
}
