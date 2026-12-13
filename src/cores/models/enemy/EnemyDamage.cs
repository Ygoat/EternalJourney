namespace EternalJourney.Cores.Models.Enemy;

using System;

/// <summary>
/// 敵の損傷段階（見た目の表現に使う）
/// </summary>
public enum EnemyDamageStage
{
    /// <summary>
    /// 無傷（耐久 2/3 以上）
    /// </summary>
    Intact,

    /// <summary>
    /// ヒビが入っている（耐久 1/3 以上 2/3 未満）
    /// </summary>
    Cracked,

    /// <summary>
    /// 大破寸前。ヒビが増え、黒煙を上げる（耐久 1/3 未満）
    /// </summary>
    Critical,
}

/// <summary>
/// 敵の損傷段階の計算
/// </summary>
public static class EnemyDamage
{
    /// <summary>
    /// ヒビが入り始める耐久の割合
    /// </summary>
    public const float CRACKED_RATIO = 2f / 3f;

    /// <summary>
    /// 黒煙を上げ始める耐久の割合
    /// </summary>
    public const float CRITICAL_RATIO = 1f / 3f;

    /// <summary>
    /// 耐久から損傷段階を求める
    /// </summary>
    public static EnemyDamageStage StageOf(float currentDur, float maxDur)
    {
        float ratio = maxDur > 0f ? Math.Clamp(currentDur / maxDur, 0f, 1f) : 0f;
        if (ratio < CRITICAL_RATIO)
        {
            return EnemyDamageStage.Critical;
        }
        return ratio < CRACKED_RATIO ? EnemyDamageStage.Cracked : EnemyDamageStage.Intact;
    }
}
