namespace EternalJourney.Cores.Models.Save;

using System.Collections.Generic;
using EternalJourney.Cores.Models.Stages;

/// <summary>
/// 1回のバトルの結果
/// </summary>
/// <param name="Score">スコア</param>
/// <param name="TimeSeconds">戦った時間（秒。一時停止中は含まない）</param>
/// <param name="Kills">撃破数</param>
/// <param name="Bosses">ボスの撃破数</param>
/// <param name="ThreatLevel">到達した脅威レベル（1 始まり）</param>
/// <param name="Stage">戦ったステージ</param>
/// <param name="Findings">会ったもの・起こしたことの回数（図鑑の名前ごと。省くと記録なし）</param>
/// <param name="Sunk">船を撃墜されて終わった（途中で切り上げた時は false）</param>
/// <param name="Damage">与えたダメージの内訳（省くと出さない）</param>
/// <param name="MaxDamage">1分間に与えた最大のダメージ</param>
/// <param name="MaxDps">最大の DPS（1秒あたりのダメージ）</param>
public readonly record struct BattleResult(
    int Score, float TimeSeconds, int Kills, int Bosses, int ThreatLevel, StageId Stage = StageId.Asteroid,
    IReadOnlyDictionary<string, int>? Findings = null, bool Sunk = false, DamageReport? Damage = null,
    float MaxDamage = 0f, float MaxDps = 0f);

/// <summary>
/// 結果を記録した後の比較（リザルト画面に出す）
/// </summary>
/// <param name="IsBestScore">自己ベストのスコアを更新した</param>
/// <param name="IsBestTime">自己ベストの時間を更新した</param>
/// <param name="Records">更新後の記録</param>
public readonly record struct RecordOutcome(bool IsBestScore, bool IsBestTime, PlayRecords Records);
