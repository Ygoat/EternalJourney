namespace EternalJourney.Cores.Models.Skill;

using System;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// 船のまわりに張る盾の形（見た目だけに使う。働きは DamageCut と TurretAtk で決まる）
/// </summary>
public enum ShieldForm
{
    None,

    /// <summary>
    /// 砲台の前に1枚ずつ
    /// </summary>
    Barricade,

    /// <summary>
    /// 船の全周
    /// </summary>
    Dome,
}

/// <summary>
/// 時間で切れる効果（スキルとSPスキルが掛ける）。どの値も 0 なら効果なし
/// </summary>
public readonly record struct BattleBuff
{
    /// <summary>
    /// 被ダメージの軽減の上限
    /// </summary>
    public const float MAX_DAMAGE_CUT = 0.8f;

    /// <summary>すべてのダメージの増加率（0.3 = +30%）</summary>
    public float Atk { get; init; }

    /// <summary>砲台の攻撃だけに掛かるダメージの増加率</summary>
    public float TurretAtk { get; init; }

    /// <summary>発射速度の増加率</summary>
    public float FireRate { get; init; }

    /// <summary>弾速の増加率</summary>
    public float BulletSpeed { get; init; }

    /// <summary>砲台の射程（索敵の範囲と、光線・放射の届く距離）の増加率</summary>
    public float Range { get; init; }

    /// <summary>敵に掛かっている状態異常1種類ごとの、ダメージの増加率</summary>
    public float Pursuit { get; init; }

    /// <summary>属性のない砲台も、掌握を与えるか</summary>
    public bool GrantsControl { get; init; }

    /// <summary>敵の状態異常のゲージが減らないか</summary>
    public bool HoldsStatus { get; init; }

    /// <summary>砲台が与えた状態異常の蓄積量のうち、まわりの敵にもまき散らす割合</summary>
    public float Scatter { get; init; }

    /// <summary>与えたダメージのうち、船の回復に回る割合</summary>
    public float Drain { get; init; }

    /// <summary>船が受けるダメージの軽減率</summary>
    public float DamageCut { get; init; }

    /// <summary>船のまわりで、敵と敵の弾が遅くなる割合</summary>
    public float Slow { get; init; }

    /// <summary>毎秒の回復量（満タンの間は、余りが追加HPになる）</summary>
    public float Regen { get; init; }

    /// <summary>盾の見た目</summary>
    public ShieldForm Shield { get; init; }

    /// <summary>研究と同じ種類の強化（会心・状態異常の蓄積量・装填など）</summary>
    public ResearchBonus Bonus { get; init; }

    /// <summary>
    /// 効果があるか
    /// </summary>
    public bool IsActive => this != default;

    /// <summary>
    /// 船が受けるダメージに掛ける倍率（下限あり）
    /// </summary>
    public float DamageTakenMultiplier => 1f - Math.Min(MAX_DAMAGE_CUT, DamageCut);

    public static BattleBuff operator +(BattleBuff a, BattleBuff b) => new()
    {
        Atk = a.Atk + b.Atk,
        TurretAtk = a.TurretAtk + b.TurretAtk,
        FireRate = a.FireRate + b.FireRate,
        BulletSpeed = a.BulletSpeed + b.BulletSpeed,
        Range = a.Range + b.Range,
        Pursuit = a.Pursuit + b.Pursuit,
        GrantsControl = a.GrantsControl || b.GrantsControl,
        HoldsStatus = a.HoldsStatus || b.HoldsStatus,
        Scatter = a.Scatter + b.Scatter,
        Drain = a.Drain + b.Drain,
        DamageCut = a.DamageCut + b.DamageCut,
        Slow = Math.Max(a.Slow, b.Slow),
        Regen = a.Regen + b.Regen,
        Shield = (ShieldForm)Math.Max((int)a.Shield, (int)b.Shield),
        Bonus = a.Bonus + b.Bonus,
    };
}
