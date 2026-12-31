namespace EternalJourney.Cores.Models.Weapon;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Status;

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

    /// <summary>
    /// ガトリング（細かい弾を絶え間なく撃つ）
    /// </summary>
    Gatling,

    /// <summary>
    /// 狙撃弾（溜めて撃つ重い一撃）
    /// </summary>
    Sniper,

    /// <summary>
    /// 追尾弾
    /// </summary>
    Homing,

    /// <summary>
    /// ブーメラン（行きと帰りの両方で当たる）
    /// </summary>
    Boomerang,

    /// <summary>
    /// 波動弾（うねりながら進む）
    /// </summary>
    Wave,

    /// <summary>
    /// 跳弾（当たるたびに次の敵へ跳ねる）
    /// </summary>
    Ricochet,

    /// <summary>
    /// ウイルス弾（敵を掌握し、混乱させる）
    /// </summary>
    Virus,

    /// <summary>
    /// 吸血弾（当たるたびに船を直す）
    /// </summary>
    Leech,

    /// <summary>
    /// 雷撃弾（近くの敵へ稲妻が走る）
    /// </summary>
    Thunder,

    /// <summary>
    /// ミサイル
    /// </summary>
    Missile,

    /// <summary>
    /// 多連装ミサイル
    /// </summary>
    SwarmMissile,

    /// <summary>
    /// 機雷
    /// </summary>
    Mine,

    /// <summary>
    /// クラスター弾
    /// </summary>
    Cluster,

    /// <summary>
    /// ナパーム弾
    /// </summary>
    Napalm,

    /// <summary>
    /// 冷凍弾
    /// </summary>
    CryoBomb,

    /// <summary>
    /// プラズマ球（ゆっくり進みながら周りを焼く）
    /// </summary>
    PlasmaOrb,

    /// <summary>
    /// 凍結レーザー
    /// </summary>
    FreezeLaser,

    /// <summary>
    /// 腐食レーザー
    /// </summary>
    CorrosionLaser,

    /// <summary>
    /// テスラ砲（近くの敵へ枝分かれする）
    /// </summary>
    Tesla,

    /// <summary>
    /// 極太ビーム
    /// </summary>
    MegaBeam,

    /// <summary>
    /// 毒霧
    /// </summary>
    Toxic,

    /// <summary>
    /// プラズマ火炎（細く長い炎）
    /// </summary>
    PlasmaTorch,
}

/// <summary>
/// 武器の働き（相性・進化・研究カードの効き目は、種類の名前ではなくこれで決める）
/// </summary>
[Flags]
public enum WeaponEffect
{
    None = 0,

    /// <summary>もともと敵を貫く</summary>
    Pierce = 1 << 0,

    /// <summary>敵を追いかける</summary>
    Homing = 1 << 1,

    /// <summary>弾は破裂せず、飛びながら爆発を起こす</summary>
    Pulse = 1 << 2,

    /// <summary>船を直す</summary>
    Leech = 1 << 3,
}

/// <summary>
/// 武器の性能（表示用。実際の値は武器と弾のシーンにあり、ずれていないかはテストで確かめる）
/// </summary>
/// <param name="Damage">1発（照射・放射は1回）の威力</param>
/// <param name="Interval">撃つ間隔（秒。溜める武器は溜める時間）</param>
/// <param name="Pellets">一度に撃つ弾の数</param>
/// <param name="IsCharge">溜めて撃つか</param>
/// <param name="Magazine">弾倉が空になるまでに撃てる回数（弾倉のない武器は 0）</param>
/// <param name="Rest">撃てない時間（秒。弾倉の交換・過熱からの復帰・空からの充電にかかる時間）</param>
public sealed record WeaponSpec(float Damage, float Interval, int Pellets = 1, bool IsCharge = false, int Magazine = 0, float Rest = 0f);

/// <summary>
/// 武器の定義
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Kind">分類（選択画面のタブ・クルーの得意・相性の判定に使う）</param>
/// <param name="Name">表示名</param>
/// <param name="TraitType">撃てない時間の仕組み</param>
/// <param name="Description">説明文（性質）</param>
/// <param name="ScenePath">武器シーンのパス</param>
/// <param name="IconPath">アイコン（砲台の画像のパス）</param>
/// <param name="Spec">性能</param>
/// <param name="AtkMultiplier">船に積んだときの威力の倍率（敵の砲も同じシーンを使うので、武器の強さの調整はここで行う）</param>
/// <param name="Effects">武器の働き</param>
/// <param name="Element">状態異常の属性（なければ null。溜まる量と威力は StatusConfig.json にある）</param>
/// <param name="Shot">射撃方法（選択画面に出す短い言葉）</param>
/// <param name="Special">属性のほかの効果（選択画面に出す短い言葉。なければ空）</param>
public sealed record WeaponDefinition(
    WeaponType Type, WeaponKind Kind, string Name, WeaponTraitType TraitType, string Description, string ScenePath, string IconPath,
    WeaponSpec Spec, float AtkMultiplier = 1f, WeaponEffect Effects = WeaponEffect.None, StatusElement? Element = null,
    string Shot = "", string Special = "")
{
    /// <summary>
    /// 特性名（なければ空）
    /// </summary>
    public string Trait => WeaponCatalog.TraitName(TraitType);

    /// <summary>
    /// 効果の一覧（属性と、そのほかの効果。なければ「なし」）
    /// </summary>
    public string EffectText
    {
        get
        {
            string[] parts = new[] { Element is StatusElement element ? StatusElements.NameOf(element) : "", Special }
                .Where(text => text.Length > 0).ToArray();
            return parts.Length > 0 ? string.Join("・", parts) : "なし";
        }
    }

    /// <summary>
    /// リロード方式（仕組みと、撃てない時間）
    /// </summary>
    public string ReloadText => TraitType switch
    {
        WeaponTraitType.Reload => $"弾倉{Spec.Magazine}発/{Spec.Rest:0.#}秒",
        WeaponTraitType.Overheat => $"過熱停止/{Spec.Rest:0.#}秒",
        WeaponTraitType.Battery => $"自動充電/{Spec.Rest:0.#}秒",
        WeaponTraitType.Charge => "1発ごとに溜め",
        _ => "不要",
    };

    /// <summary>
    /// その働きを持つか
    /// </summary>
    public bool Has(WeaponEffect effect) => (Effects & effect) != 0;
}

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
    /// 研究で増やせる追加砲塔の数（銃座のとなりに1つずつ）
    /// </summary>
    public const int MAX_EXTRA_TURRETS = SLOT_COUNT;

    /// <summary>
    /// 船の武器全体の威力（敵も同じ武器シーンを使うので、船に積んだときだけ掛ける）。
    /// 武器を並べるだけでは押し切れず、状態異常の掛け合わせで差が付くよう低めにしている
    /// </summary>
    public const float PLAYER_DAMAGE = 0.75f;

    /// <summary>
    /// 船に積んだときの威力の倍率（全体・武器ごとの調整・強化レベル）
    /// </summary>
    public static float MountMultiplier(WeaponDefinition weapon, int level) =>
        PLAYER_DAMAGE * weapon.AtkMultiplier * (1f + ProgressCatalog.WEAPON_ATK_PER_LEVEL * level);

    /// <summary>
    /// 選択可能な武器（選択画面の並び順）
    /// </summary>
    public static readonly IReadOnlyList<WeaponDefinition> All = new[]
    {
        // 弾
        new WeaponDefinition(WeaponType.Normal, WeaponKind.Bullet, "通常弾", WeaponTraitType.Reload, "弾を連射し、当たった敵を腐食させる",
            "res://src/weapon/01_NormalWeapon.tscn", "res://assets/pixel/ui/gun_normal.png", new WeaponSpec(1f, 0.1f, Magazine: 48, Rest: 2f), AtkMultiplier: 0.85f, Element: StatusElement.Corrosion,
            Shot: "連射"),
        new WeaponDefinition(WeaponType.Penetrate, WeaponKind.Bullet, "貫通弾", WeaponTraitType.None, "敵を貫通する弾を撃ち、当たった敵の装甲を壊す",
            "res://src/weapon/02_PenetrateWeapon.tscn", "res://assets/pixel/ui/gun_penetrate.png", new WeaponSpec(1f, 0.1f), AtkMultiplier: 1.1f, Effects: WeaponEffect.Pierce, Element: StatusElement.ArmorBreak,
            Shot: "連射", Special: "貫通"),
        new WeaponDefinition(WeaponType.Scatter, WeaponKind.Bullet, "拡散弾", WeaponTraitType.Reload, "扇状に5発の弾をばらまき、装甲を壊す。群れで来る敵に強い",
            "res://src/weapon/08_ScatterWeapon.tscn", "res://assets/pixel/ui/gun_scatter.png", new WeaponSpec(1f, 0.35f, Pellets: 5, Magazine: 8, Rest: 2.2f), AtkMultiplier: 1.85f, Element: StatusElement.ArmorBreak,
            Shot: "扇状に5発"),
        new WeaponDefinition(WeaponType.Gatling, WeaponKind.Bullet, "ガトリング", WeaponTraitType.Overheat, "細かい弾を絶え間なくばらまく。撃ち続けると焼け付く",
            "res://src/weapon/09_GatlingWeapon.tscn", "res://assets/pixel/ui/gun_gatling.png", new WeaponSpec(0.6f, 0.05f, Rest: 2.4f), AtkMultiplier: 2.1f,
            Shot: "高速連射"),
        new WeaponDefinition(WeaponType.Sniper, WeaponKind.Bullet, "狙撃弾", WeaponTraitType.Charge, "溜めてから重い一撃を撃つ。4体まで貫き、装甲を大きく壊す",
            "res://src/weapon/10_SniperWeapon.tscn", "res://assets/pixel/ui/gun_sniper.png", new WeaponSpec(18f, 1.5f, IsCharge: true), AtkMultiplier: 1.15f, Effects: WeaponEffect.Pierce, Element: StatusElement.ArmorBreak,
            Shot: "溜め撃ち", Special: "4体貫通"),
        new WeaponDefinition(WeaponType.Homing, WeaponKind.Bullet, "追尾弾", WeaponTraitType.Reload, "近くの敵を追いかける弾を撃つ。外れにくい",
            "res://src/weapon/11_HomingWeapon.tscn", "res://assets/pixel/ui/gun_homing.png", new WeaponSpec(1f, 0.14f, Magazine: 30, Rest: 1.8f), AtkMultiplier: 1.4f, Effects: WeaponEffect.Homing,
            Shot: "追尾弾を連射"),
        new WeaponDefinition(WeaponType.Boomerang, WeaponKind.Bullet, "ブーメラン", WeaponTraitType.None, "戻ってくる刃を投げる。行きと帰りで2度、通り道の敵を切る",
            "res://src/weapon/12_BoomerangWeapon.tscn", "res://assets/pixel/ui/gun_boomerang.png", new WeaponSpec(3f, 0.5f), AtkMultiplier: 1.3f, Effects: WeaponEffect.Pierce,
            Shot: "往復する刃", Special: "2回命中"),
        new WeaponDefinition(WeaponType.Wave, WeaponKind.Bullet, "波動弾", WeaponTraitType.None, "うねりながら進む幅の広い弾を撃つ。3体まで貫く",
            "res://src/weapon/13_WaveWeapon.tscn", "res://assets/pixel/ui/gun_wave.png", new WeaponSpec(1.1f, 0.16f), AtkMultiplier: 1.25f, Effects: WeaponEffect.Pierce,
            Shot: "波打つ連射", Special: "3体貫通"),
        new WeaponDefinition(WeaponType.Ricochet, WeaponKind.Bullet, "跳弾", WeaponTraitType.Reload, "当たるたびに次の敵へ跳ねる。固まった敵を渡り歩く",
            "res://src/weapon/14_RicochetWeapon.tscn", "res://assets/pixel/ui/gun_ricochet.png", new WeaponSpec(1.3f, 0.2f, Magazine: 20, Rest: 1.6f), AtkMultiplier: 1.15f,
            Shot: "連射", Special: "敵へ跳ねる"),
        new WeaponDefinition(WeaponType.Virus, WeaponKind.Bullet, "ウイルス弾", WeaponTraitType.Reload, "敵の照準を狂わせ、やがて混乱させて同士討ちさせる",
            "res://src/weapon/15_VirusWeapon.tscn", "res://assets/pixel/ui/gun_virus.png", new WeaponSpec(0.8f, 0.16f, Magazine: 26, Rest: 2f), AtkMultiplier: 1.4f, Element: StatusElement.Control,
            Shot: "連射"),
        new WeaponDefinition(WeaponType.Leech, WeaponKind.Bullet, "吸血弾", WeaponTraitType.Reload, "当たるたびに船のHPを少し回復する",
            "res://src/weapon/16_LeechWeapon.tscn", "res://assets/pixel/ui/gun_leech.png", new WeaponSpec(0.9f, 0.14f, Magazine: 32, Rest: 2f), AtkMultiplier: 1.9f, Effects: WeaponEffect.Leech,
            Shot: "連射", Special: "船のHP回復"),
        new WeaponDefinition(WeaponType.Thunder, WeaponKind.Bullet, "雷撃弾", WeaponTraitType.Reload, "当たった敵から近くの3体へ稲妻が走り、まとめて感電させる",
            "res://src/weapon/17_ThunderWeapon.tscn", "res://assets/pixel/ui/gun_thunder.png", new WeaponSpec(2.3f, 0.32f, Magazine: 12, Rest: 1.8f), Element: StatusElement.Shock,
            Shot: "連射", Special: "3体連鎖"),

        // 爆発
        new WeaponDefinition(WeaponType.Explosion, WeaponKind.Explosion, "爆発弾", WeaponTraitType.Charge, "溜めてから威力3倍の爆発弾を撃つ",
            "res://src/weapon/03_ExplosionWeapon.tscn", "res://assets/pixel/ui/gun_explosion.png", new WeaponSpec(12f, 0.75f, IsCharge: true), AtkMultiplier: 0.42f,
            Shot: "溜め撃ち", Special: "爆発"),
        new WeaponDefinition(WeaponType.Missile, WeaponKind.Explosion, "ミサイル", WeaponTraitType.Reload, "加速しながら敵を追い、当たると爆発する",
            "res://src/weapon/18_MissileWeapon.tscn", "res://assets/pixel/ui/gun_missile.png", new WeaponSpec(3.4f, 0.6f, Magazine: 4, Rest: 1.8f), Effects: WeaponEffect.Homing,
            Shot: "追尾ミサイル", Special: "爆発"),
        new WeaponDefinition(WeaponType.SwarmMissile, WeaponKind.Explosion, "多連装ミサイル", WeaponTraitType.None, "小さな追尾ミサイルを5発まとめて放つ",
            "res://src/weapon/19_SwarmMissileWeapon.tscn", "res://assets/pixel/ui/gun_multimissile.png", new WeaponSpec(0.8f, 1.2f, Pellets: 5), AtkMultiplier: 1.25f, Effects: WeaponEffect.Homing,
            Shot: "追尾弾5発", Special: "爆発"),
        new WeaponDefinition(WeaponType.Mine, WeaponKind.Explosion, "機雷", WeaponTraitType.None, "船のまわりに機雷をまく。触れるか7秒たつと大きく爆発する",
            "res://src/weapon/20_MineWeapon.tscn", "res://assets/pixel/ui/gun_mine.png", new WeaponSpec(6f, 1f),
            Shot: "周囲に設置", Special: "大爆発"),
        new WeaponDefinition(WeaponType.Cluster, WeaponKind.Explosion, "クラスター弾", WeaponTraitType.None, "破裂すると、まわりに6つの小さな爆発が広がる",
            "res://src/weapon/21_ClusterWeapon.tscn", "res://assets/pixel/ui/gun_cluster.png", new WeaponSpec(3f, 1.1f), AtkMultiplier: 1.55f,
            Shot: "単発", Special: "爆発・6分裂"),
        new WeaponDefinition(WeaponType.Napalm, WeaponKind.Explosion, "ナパーム弾", WeaponTraitType.None, "3秒燃え続ける炎を広げ、入ってきた敵を燃やす",
            "res://src/weapon/22_NapalmWeapon.tscn", "res://assets/pixel/ui/gun_napalm.png", new WeaponSpec(1.8f, 1.1f), Element: StatusElement.Burn,
            Shot: "単発", Special: "炎の床"),
        new WeaponDefinition(WeaponType.CryoBomb, WeaponKind.Explosion, "冷凍弾", WeaponTraitType.None, "爆風に触れた敵を凍らせて鈍らせる",
            "res://src/weapon/23_CryoWeapon.tscn", "res://assets/pixel/ui/gun_cryo.png", new WeaponSpec(3f, 1.2f), AtkMultiplier: 1.6f, Element: StatusElement.Freeze,
            Shot: "単発", Special: "爆発"),
        new WeaponDefinition(WeaponType.PlasmaOrb, WeaponKind.Explosion, "プラズマ球", WeaponTraitType.None, "ゆっくり進む大きな球が、通り道のまわりを焼き続ける",
            "res://src/weapon/24_PlasmaWeapon.tscn", "res://assets/pixel/ui/gun_plasma.png", new WeaponSpec(3f, 1.8f), AtkMultiplier: 2.2f, Effects: WeaponEffect.Pierce | WeaponEffect.Pulse,
            Shot: "低速の球", Special: "貫通・周囲焼き"),

        // レーザー
        new WeaponDefinition(WeaponType.Laser, WeaponKind.Laser, "レーザー", WeaponTraitType.Battery, "最寄りの敵を照射し続ける",
            "res://src/weapon/04_LaserWeapon.tscn", "res://assets/pixel/ui/gun_laser.png", new WeaponSpec(1.5f, 0.1f, Rest: 8f), AtkMultiplier: 2.1f,
            Shot: "1体に照射"),
        new WeaponDefinition(WeaponType.PiercingLaser, WeaponKind.Laser, "貫通レーザー", WeaponTraitType.Battery, "射線上の敵をまとめて照射する",
            "res://src/weapon/05_PiercingLaserWeapon.tscn", "res://assets/pixel/ui/gun_piercing.png", new WeaponSpec(1.2f, 0.1f, Rest: 8f), AtkMultiplier: 1.8f, Effects: WeaponEffect.Pierce,
            Shot: "直線に照射", Special: "貫通"),
        new WeaponDefinition(WeaponType.FreezeLaser, WeaponKind.Laser, "凍結レーザー", WeaponTraitType.Battery, "照射した敵を凍らせて鈍らせる",
            "res://src/weapon/25_FreezeLaserWeapon.tscn", "res://assets/pixel/ui/gun_freeze.png", new WeaponSpec(1.15f, 0.1f, Rest: 8f), AtkMultiplier: 2.4f, Element: StatusElement.Freeze,
            Shot: "1体に照射"),
        new WeaponDefinition(WeaponType.CorrosionLaser, WeaponKind.Laser, "腐食レーザー", WeaponTraitType.Battery, "照射した敵を腐食させ続ける",
            "res://src/weapon/26_CorrosionLaserWeapon.tscn", "res://assets/pixel/ui/gun_corrosion.png", new WeaponSpec(1f, 0.1f, Rest: 8f), AtkMultiplier: 1.5f, Element: StatusElement.Corrosion,
            Shot: "1体に照射"),
        new WeaponDefinition(WeaponType.Tesla, WeaponKind.Laser, "テスラ砲", WeaponTraitType.Battery, "射程は短いが、当たった敵から近くの4体へ電撃が枝分かれし、感電させる",
            "res://src/weapon/27_TeslaWeapon.tscn", "res://assets/pixel/ui/gun_tesla.png", new WeaponSpec(1.05f, 0.1f, Rest: 8f), AtkMultiplier: 1.55f, Element: StatusElement.Shock,
            Shot: "近距離に放電", Special: "4体連鎖"),
        new WeaponDefinition(WeaponType.MegaBeam, WeaponKind.Laser, "極太ビーム", WeaponTraitType.Battery, "太いビームで射線上をまとめて焼き払う。満タンまで溜めないと撃てない",
            "res://src/weapon/28_MegaBeamWeapon.tscn", "res://assets/pixel/ui/gun_mega.png", new WeaponSpec(3.2f, 0.1f, Rest: 4.44f), AtkMultiplier: 1.4f, Effects: WeaponEffect.Pierce,
            Shot: "極太の照射", Special: "貫通"),

        // 放射
        new WeaponDefinition(WeaponType.Flame, WeaponKind.Flame, "火炎", WeaponTraitType.Overheat, "扇状に炎を放ち、敵を燃やす",
            "res://src/weapon/06_FlameWeapon.tscn", "res://assets/pixel/ui/gun_flame.png", new WeaponSpec(0.5f, 0.2f, Rest: 2f), Element: StatusElement.Burn,
            Shot: "扇状に放射"),
        new WeaponDefinition(WeaponType.Cold, WeaponKind.Flame, "冷気", WeaponTraitType.Overheat, "扇状に冷気を放ち、敵を凍らせて鈍らせる",
            "res://src/weapon/07_ColdWeapon.tscn", "res://assets/pixel/ui/gun_cold.png", new WeaponSpec(0.45f, 0.25f, Rest: 2f), AtkMultiplier: 2.4f, Element: StatusElement.Freeze,
            Shot: "扇状に放射"),
        new WeaponDefinition(WeaponType.Toxic, WeaponKind.Flame, "毒霧", WeaponTraitType.Overheat, "とても広い範囲に霧をまき、敵を腐食させる",
            "res://src/weapon/29_ToxicWeapon.tscn", "res://assets/pixel/ui/gun_toxic.png", new WeaponSpec(0.35f, 0.25f, Rest: 2f), Element: StatusElement.Corrosion,
            Shot: "広範囲に放射"),
        new WeaponDefinition(WeaponType.PlasmaTorch, WeaponKind.Flame, "プラズマ火炎", WeaponTraitType.Overheat, "細く絞った炎を遠くまで伸ばす。狙った敵をよく燃やす",
            "res://src/weapon/30_PlasmaTorchWeapon.tscn", "res://assets/pixel/ui/gun_torch.png", new WeaponSpec(0.9f, 0.1f, Rest: 1.8f), Element: StatusElement.Burn,
            Shot: "細く長く放射"),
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
    /// 武器の分類（選択画面のタブの並び順）
    /// </summary>
    public static readonly IReadOnlyList<WeaponKind> Kinds = new[] { WeaponKind.Bullet, WeaponKind.Explosion, WeaponKind.Laser, WeaponKind.Flame };

    /// <summary>
    /// 分類の表示名
    /// </summary>
    public static string KindName(WeaponKind kind) => kind switch
    {
        WeaponKind.Bullet => "実弾",
        WeaponKind.Explosion => "爆発",
        WeaponKind.Laser => "レーザー",
        WeaponKind.Flame => "放射",
        _ => "",
    };

    /// <summary>
    /// 撃てない時間の仕組みの表示名（なければ空）
    /// </summary>
    public static string TraitName(WeaponTraitType type) => type switch
    {
        WeaponTraitType.Reload => "リロード",
        WeaponTraitType.Overheat => "オーバーヒート",
        WeaponTraitType.Charge => "チャージ",
        WeaponTraitType.Battery => "バッテリー",
        _ => "",
    };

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
