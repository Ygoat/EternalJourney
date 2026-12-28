namespace EternalJourney.App.Domain;

using System;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Repositories;

/// <summary>
/// セーブデータレポジトリインターフェース（設定・前回の構成・記録）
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
    /// 自己ベストと累計の記録
    /// </summary>
    PlayRecords Records { get; }

    /// <summary>
    /// 設定を変える（ファイルへの書き込みは Flush まで待つ。スライダーを動かすたびに書かないため）
    /// </summary>
    void SetSettings(PlaySettings settings);

    /// <summary>
    /// 出撃の構成を保存する
    /// </summary>
    void SetLoadout(Loadout loadout);

    /// <summary>
    /// バトルの結果を記録に足して保存する
    /// </summary>
    RecordOutcome RecordBattle(BattleResult result);

    /// <summary>
    /// まだ書き込んでいない変更があれば書き込む
    /// </summary>
    void Flush();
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

    public PlayRecords Records => _data.Records;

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
        _data = _data with { Records = before.Add(result) };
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

    private void Write()
    {
        _dirty = false;
        _store?.Save(_data);
    }

    /// <summary>
    /// 欠けた項目を既定値で補い、使えない構成は捨てる
    /// </summary>
    private static SaveData Sanitize(SaveData? data)
    {
        if (data is null)
        {
            return new SaveData();
        }
        PlaySettings settings = data.Settings ?? new PlaySettings();
        return data with
        {
            Settings = settings with
            {
                MasterVolume = Math.Clamp(settings.MasterVolume, 0f, 1f),
                BgmVolume = Math.Clamp(settings.BgmVolume, 0f, 1f),
                ResearchPolicy = Enum.IsDefined(settings.ResearchPolicy) ? settings.ResearchPolicy : ResearchPolicy.Balanced,
            },
            Records = data.Records ?? new PlayRecords(),
            Loadout = data.Loadout?.IsValid() == true ? data.Loadout : null,
        };
    }
}
