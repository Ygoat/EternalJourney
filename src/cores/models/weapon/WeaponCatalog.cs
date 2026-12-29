namespace EternalJourney.Cores.Models.Weapon;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 船に積める武器の種類
/// </summary>
public enum WeaponType
{
    Normal,
    Penetrate,
    Explosion,
    Laser,
    PiercingLaser,
    Flame,
    Cold,

    /// <summary>
    /// 拡散弾（扇状に複数発をばらまく）
    /// </summary>
    Scatter,
}

/// <summary>
/// 武器の性能（表示用。実際の値は武器と弾のシーンにあり、ずれていないかはテストで確かめる）
/// </summary>
/// <param name="Damage">1発（照射・放射は1回）の威力</param>
/// <param name="Interval">撃つ間隔（秒。溜める武器は溜める時間）</param>
/// <param name="Pellets">一度に撃つ弾の数</param>
/// <param name="IsCharge">溜めて撃つか</param>
public sealed record WeaponSpec(float Damage, float Interval, int Pellets = 1, bool IsCharge = false);

/// <summary>
/// 武器の定義
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Name">表示名</param>
/// <param name="Trait">特性名（なければ空）</param>
/// <param name="Description">説明文（性質）</param>
/// <param name="ScenePath">武器シーンのパス</param>
/// <param name="IconPath">アイコン（砲台の画像のパス）</param>
/// <param name="Spec">性能</param>
/// <param name="AtkMultiplier">船に積んだときの威力の倍率（敵の砲も同じシーンを使うので、武器の強さの調整はここで行う）</param>
public sealed record WeaponDefinition(WeaponType Type, string Name, string Trait, string Description, string ScenePath, string IconPath, WeaponSpec Spec, float AtkMultiplier = 1f);

/// <summary>
/// 武器のマスタ
/// </summary>
public static class WeaponCatalog
{
    /// <summary>
    /// 銃座の数
    /// </summary>
    public const int SLOT_COUNT = 4;

    /// <summary>
    /// 選択可能な武器（選択画面の並び順）
    /// </summary>
    public static readonly IReadOnlyList<WeaponDefinition> All = new[]
    {
        new WeaponDefinition(WeaponType.Normal, "通常弾", "リロード", "弾を連射し、当たった敵に毒を与える",
            "res://src/weapon/01_NormalWeapon.tscn", "res://assets/pixel/ui/gun_normal.png", new WeaponSpec(1f, 0.1f)),
        new WeaponDefinition(WeaponType.Penetrate, "貫通弾", "", "敵を貫通し、当たった敵を止める弾を撃つ",
            "res://src/weapon/02_PenetrateWeapon.tscn", "res://assets/pixel/ui/gun_penetrate.png", new WeaponSpec(1f, 0.1f)),
        new WeaponDefinition(WeaponType.Explosion, "爆発弾", "チャージ", "溜めてから威力3倍の爆発弾を撃つ",
            "res://src/weapon/03_ExplosionWeapon.tscn", "res://assets/pixel/ui/gun_explosion.png", new WeaponSpec(12f, 0.75f, IsCharge: true), AtkMultiplier: 0.35f),
        new WeaponDefinition(WeaponType.Laser, "レーザー", "バッテリー", "最寄りの敵を照射し続ける",
            "res://src/weapon/04_LaserWeapon.tscn", "res://assets/pixel/ui/gun_laser.png", new WeaponSpec(1.5f, 0.1f)),
        new WeaponDefinition(WeaponType.PiercingLaser, "貫通レーザー", "バッテリー", "射線上の敵をまとめて照射する",
            "res://src/weapon/05_PiercingLaserWeapon.tscn", "res://assets/pixel/ui/gun_piercing.png", new WeaponSpec(1.2f, 0.1f)),
        new WeaponDefinition(WeaponType.Flame, "火炎", "オーバーヒート", "扇状に炎を放ち毒を与える",
            "res://src/weapon/06_FlameWeapon.tscn", "res://assets/pixel/ui/gun_flame.png", new WeaponSpec(0.5f, 0.2f)),
        new WeaponDefinition(WeaponType.Cold, "冷気", "オーバーヒート", "扇状に冷気を放ちスタンさせる",
            "res://src/weapon/07_ColdWeapon.tscn", "res://assets/pixel/ui/gun_cold.png", new WeaponSpec(0.45f, 0.25f)),
        new WeaponDefinition(WeaponType.Scatter, "拡散弾", "リロード", "扇状に5発の弾をばらまく。群れで来る敵に強い",
            "res://src/weapon/08_ScatterWeapon.tscn", "res://assets/pixel/ui/gun_scatter.png", new WeaponSpec(1f, 0.35f, Pellets: 5)),
    };

    /// <summary>
    /// 既定の配置（左上・左下・右上・右下。最初から使える武器だけ）
    /// </summary>
    public static readonly IReadOnlyList<WeaponType> DefaultLoadout = new[]
    {
        WeaponType.Normal, WeaponType.Laser, WeaponType.Flame, WeaponType.Normal,
    };

    private static readonly Dictionary<WeaponType, WeaponDefinition> _byType = All.ToDictionary(d => d.Type);

    /// <summary>
    /// 種類から定義を取得する
    /// </summary>
    public static WeaponDefinition Get(WeaponType type) =>
        _byType.TryGetValue(type, out WeaponDefinition? def)
            ? def
            : throw new ArgumentOutOfRangeException(nameof(type), type, "未定義の武器");

    /// <summary>
    /// 種類の並び順（選択画面の番号）
    /// </summary>
    public static int IndexOf(WeaponType type) => All.ToList().FindIndex(d => d.Type == type);

    /// <summary>
    /// 銃座の表示名
    /// </summary>
    public static string SlotName(int slot) => slot switch
    {
        0 => "左上",
        1 => "左下",
        2 => "右上",
        3 => "右下",
        _ => "",
    };
}
