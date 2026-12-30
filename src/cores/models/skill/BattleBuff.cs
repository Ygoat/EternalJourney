namespace EternalJourney.Cores.Models.Skill;

using System;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// 時間で切れる強化・弱体の効果（スキルとSPスキルが掛ける）。どの値も 0 なら効果なし
/// </summary>
public readonly record struct BattleBuff
{
    /// <summary>
    /// 敵の攻撃力の下限（元の値に対する倍率）
    /// </summary>
    public const float MIN_ENEMY_ATK = 0.2f;

    /// <summary>船の攻撃補正（0.3 = +30%）</summary>
    public float ShipAtk { get; init; }

    /// <summary>武器の攻撃倍率の増加率</summary>
    public float WeaponAtk { get; init; }

    /// <summary>弾の攻撃倍率の増加率</summary>
    public float BulletAtk { get; init; }

    /// <summary>発射速度の増加率</summary>
    public float FireRate { get; init; }

    /// <summary>弾速の増加率</summary>
    public float BulletSpeed { get; init; }

    /// <summary>敵の装甲を無視する量</summary>
    public float ArmorPierce { get; init; }

    /// <summary>船の防御（負なら下がる）</summary>
    public float ShipDef { get; init; }

    /// <summary>毎秒の回復量</summary>
    public float Regen { get; init; }

    /// <summary>船のバリア（1 以上で無敵）</summary>
    public int Barrier { get; init; }

    /// <summary>敵の攻撃力の低下率（0.5 = 半減）</summary>
    public float EnemyAtkCut { get; init; }

    /// <summary>敵の発射間隔の増加率（1 = 2倍）</summary>
    public float EnemyFireDelay { get; init; }

    /// <summary>研究と同じ種類の強化（弾数・貫通・会心・進化など）</summary>
    public ResearchBonus Bonus { get; init; }

    /// <summary>
    /// 効果があるか
    /// </summary>
    public bool IsActive => this != default;

    /// <summary>
    /// 敵の攻撃力に掛ける倍率（下限あり）
    /// </summary>
    public float EnemyAtkMultiplier => Math.Max(MIN_ENEMY_ATK, 1f - EnemyAtkCut);

    /// <summary>
    /// 敵の発射間隔に掛ける倍率
    /// </summary>
    public float EnemyFireIntervalMultiplier => 1f + EnemyFireDelay;

    /// <summary>
    /// 重ね掛けした効果（バリアは重ねても変わらない）
    /// </summary>
    public BattleBuff Stacked(int count) => new()
    {
        ShipAtk = ShipAtk * count,
        WeaponAtk = WeaponAtk * count,
        BulletAtk = BulletAtk * count,
        FireRate = FireRate * count,
        BulletSpeed = BulletSpeed * count,
        ArmorPierce = ArmorPierce * count,
        ShipDef = ShipDef * count,
        Regen = Regen * count,
        Barrier = Barrier,
        EnemyAtkCut = EnemyAtkCut * count,
        EnemyFireDelay = EnemyFireDelay * count,
        Bonus = Bonus.Stacked(count),
    };

    public static BattleBuff operator +(BattleBuff a, BattleBuff b) => new()
    {
        ShipAtk = a.ShipAtk + b.ShipAtk,
        WeaponAtk = a.WeaponAtk + b.WeaponAtk,
        BulletAtk = a.BulletAtk + b.BulletAtk,
        FireRate = a.FireRate + b.FireRate,
        BulletSpeed = a.BulletSpeed + b.BulletSpeed,
        ArmorPierce = a.ArmorPierce + b.ArmorPierce,
        ShipDef = a.ShipDef + b.ShipDef,
        Regen = a.Regen + b.Regen,
        Barrier = a.Barrier + b.Barrier,
        EnemyAtkCut = a.EnemyAtkCut + b.EnemyAtkCut,
        EnemyFireDelay = a.EnemyFireDelay + b.EnemyFireDelay,
        Bonus = a.Bonus + b.Bonus,
    };
}
