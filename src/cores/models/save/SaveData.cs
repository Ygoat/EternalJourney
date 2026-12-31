namespace EternalJourney.Cores.Models.Save;

using System.Collections.Generic;
using EternalJourney.Cores.Models.Display;
using EternalJourney.Cores.Models.Launch;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// セーブデータ全体
/// </summary>
public sealed record SaveData
{
    /// <summary>
    /// 形式の版（項目の意味を変えるときに上げる）。2: 進み具合（コア・解放・強化）を追加　3: スキルとSPスキルを入れ替え
    /// </summary>
    public const int CURRENT_VERSION = 3;

    /// <summary>
    /// 進み具合が入った版
    /// </summary>
    public const int PROGRESS_VERSION = 2;

    /// <summary>
    /// スキルとSPスキルを入れ替えた版
    /// </summary>
    public const int SKILL_VERSION = 3;

    public int Version { get; init; } = CURRENT_VERSION;

    /// <summary>
    /// 設定
    /// </summary>
    public PlaySettings Settings { get; init; } = new();

    /// <summary>
    /// 前回の出撃の構成（まだ出撃していなければ null）
    /// </summary>
    public Loadout? Loadout { get; init; }

    /// <summary>
    /// 保存しておくビルド（空の枠は null）
    /// </summary>
    public IReadOnlyList<Loadout?> Builds { get; init; } = BuildSlots.Empty;

    /// <summary>
    /// 不時着している場所（撃墜されて、まだ飛び立っていない時だけ。次の出撃はここから始まる）
    /// </summary>
    public CrashSite? CrashSite { get; init; }

    /// <summary>
    /// 記録
    /// </summary>
    public PlayRecords Records { get; init; } = new();

    /// <summary>
    /// 最近のバトルの戦歴（新しい順）
    /// </summary>
    public IReadOnlyList<BattleRecord> History { get; init; } = BattleHistory.Empty;

    /// <summary>
    /// 進み具合
    /// </summary>
    public ProgressData Progress { get; init; } = new();
}

/// <summary>
/// 設定
/// </summary>
public sealed record PlaySettings
{
    /// <summary>
    /// 全体の音量（0〜1）
    /// </summary>
    public float MasterVolume { get; init; } = 0.8f;

    /// <summary>
    /// BGM の音量（0〜1）
    /// </summary>
    public float BgmVolume { get; init; } = 0.7f;

    /// <summary>
    /// 効果音の音量（0〜1）
    /// </summary>
    public float SeVolume { get; init; } = 1f;

    /// <summary>
    /// Auto モード（バトルで最後に選んだ状態を次のバトルへ引き継ぐ）
    /// </summary>
    public bool AutoMode { get; init; }

    /// <summary>
    /// Auto モードで研究カードを選ぶ方針
    /// </summary>
    public ResearchPolicy ResearchPolicy { get; init; }

    /// <summary>
    /// 自動クイック強化（リザルトの秒読みが終わったら、装備を強化して次の戦闘へ進む）
    /// </summary>
    public bool AutoQuickUpgrade { get; init; }

    /// <summary>
    /// 画面の大きさ
    /// </summary>
    public WindowSize WindowSize { get; init; }
}

/// <summary>
/// 自己ベストと累計の記録
/// </summary>
public sealed record PlayRecords
{
    public int BestScore { get; init; }

    public float BestTimeSeconds { get; init; }

    public int BestThreatLevel { get; init; }

    public int TotalBattles { get; init; }

    public long TotalKills { get; init; }

    public int TotalBosses { get; init; }

    public double TotalTimeSeconds { get; init; }

    /// <summary>
    /// バトルの結果を足した記録を作る
    /// </summary>
    public PlayRecords Add(BattleResult result) => this with
    {
        BestScore = System.Math.Max(BestScore, result.Score),
        BestTimeSeconds = System.Math.Max(BestTimeSeconds, result.TimeSeconds),
        BestThreatLevel = System.Math.Max(BestThreatLevel, result.ThreatLevel),
        TotalBattles = TotalBattles + 1,
        TotalKills = TotalKills + result.Kills,
        TotalBosses = TotalBosses + result.Bosses,
        TotalTimeSeconds = TotalTimeSeconds + result.TimeSeconds,
    };
}
