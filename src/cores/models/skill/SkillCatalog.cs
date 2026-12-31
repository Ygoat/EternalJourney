namespace EternalJourney.Cores.Models.Skill;

using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// スキルの定義
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Group">分類</param>
/// <param name="Name">表示名</param>
/// <param name="Description">説明文</param>
/// <param name="IconPath">アイコン</param>
/// <param name="Tone">効果の系統（アイコンの色とタグ）</param>
/// <param name="Duration">効果の長さ（秒。0 なら発動した瞬間の効果だけ）</param>
/// <param name="Buff">時間で切れる効果</param>
/// <param name="Shell">発動した瞬間に得る追加HP</param>
/// <param name="Ignites">発動した瞬間に、敵の状態異常を起爆するか</param>
/// <param name="Assists">船のまわりに援護が出るか（中身は src/support の各ノードが決める）</param>
/// <param name="Extendable">研究の「効果延長」で伸びるか（回復と追加HPは伸びない）</param>
/// <param name="Cooldown">待ち時間（秒）</param>
/// <param name="ButtonLabel">バトルのボタンに書く名前（省くと表示名。長い名前を、言葉の切れ目で折り返すときに使う）</param>
public sealed record SkillDefinition(
    SkillType Type,
    SkillGroup Group,
    string Name,
    string Description,
    string IconPath,
    EffectTone Tone,
    float Duration = SkillCatalog.BASE_DURATION,
    BattleBuff Buff = default,
    float Shell = 0f,
    bool Ignites = false,
    bool Assists = false,
    bool Extendable = true,
    float Cooldown = SkillCatalog.BASE_COOLDOWN,
    string? ButtonLabel = null)
{
    /// <summary>
    /// 船を回復するか
    /// </summary>
    public bool Heals => Buff.Regen > 0f || Buff.Drain > 0f || Buff.Bonus.RepairDropRate > 0f;

    /// <summary>
    /// 効果延長が効くか
    /// </summary>
    public bool CanExtend => Duration > 0f && Extendable;

    /// <summary>
    /// 説明文（効果の長さつき）
    /// </summary>
    public string FullDescription => Duration > 0f ? $"{Description}\n持続{Duration:0.#}秒。" : Description;
}

/// <summary>
/// スキルのマスタ（仕様は docs/SKILL一覧.md。威力と倍率は仮の値）
/// </summary>
public static class SkillCatalog
{
    /// <summary>
    /// 効果の基本の長さ（秒）
    /// </summary>
    public const float BASE_DURATION = 8f;

    /// <summary>
    /// 援護の基本の長さ（秒）
    /// </summary>
    private const float ASSIST_DURATION = 6f;

    /// <summary>
    /// 基本の待ち時間（秒）
    /// </summary>
    public const float BASE_COOLDOWN = 20f;

    /// <summary>
    /// 選べるスキル（選択画面の並び順）
    /// </summary>
    public static readonly IReadOnlyList<SkillDefinition> All = new[]
    {
        // 攻撃
        new SkillDefinition(SkillType.RapidFire, SkillGroup.Attack, "速射", "発射レートが50%上がる。", Icon("weapon_spd"), EffectTone.Rapid,
            Buff: new() { FireRate = 0.5f }),
        new SkillDefinition(SkillType.PowerShot, SkillGroup.Attack, "強撃", "すべての攻撃の威力が50%上がる。", Icon("weapon_atk"), EffectTone.Attack,
            Buff: new() { Atk = 0.5f }),
        new SkillDefinition(SkillType.Critical, SkillGroup.Attack, "会心", "攻撃が40%の確率で2倍の大ダメージになる。", Icon("critical"), EffectTone.Attack,
            Buff: new() { Bonus = new() { CritRate = 0.4f } }),
        new SkillDefinition(SkillType.SwiftShot, SkillGroup.Attack, "高速弾", "弾速が40%上がり、逃げる敵にも当たりやすくなる。", Icon("bullet_spd"), EffectTone.Bullet,
            Buff: new() { BulletSpeed = 0.4f }),
        new SkillDefinition(SkillType.Extend, SkillGroup.Attack, "展開", "砲台の射程が40%伸びる。\n遠くの敵から撃ち始める。", Icon("long_range"), EffectTone.Rapid,
            Buff: new() { Range = 0.4f }),

        // 状態異常
        new SkillDefinition(SkillType.Amplify, SkillGroup.Status, "増幅", "状態異常の溜まる量が2倍になる。\n属性のない砲台は「掌握」を与える。", Icon("venom"), EffectTone.Poison,
            Buff: new() { GrantsControl = true, Bonus = new() { StatusGainRate = 1f } }),
        new SkillDefinition(SkillType.Pursuit, SkillGroup.Status, "追撃", "敵に掛かっている状態異常1種類ごとに、ダメージが25%増える。", Icon("boss"), EffectTone.Poison,
            Buff: new() { Pursuit = 0.25f }),
        new SkillDefinition(SkillType.Ignite, SkillGroup.Status, "起爆", "敵に掛かっている状態異常を、すべてLv3に引き上げる。\nすでにLv3の敵は、ランダムな掛け合わせで起爆する。", Icon("ignite"), EffectTone.Blast,
            Duration: 0f, Ignites: true),
        new SkillDefinition(SkillType.Hold, SkillGroup.Status, "固着", "敵の状態異常のゲージが減らなくなる。", Icon("hold"), EffectTone.Poison,
            Buff: new() { HoldsStatus = true }),
        new SkillDefinition(SkillType.Scatter, SkillGroup.Status, "拡散", "砲台の攻撃が当たると、まわりの敵にも同じ状態異常が半分の量だけ溜まる。", Icon("scatter"), EffectTone.Poison,
            Buff: new() { Scatter = 0.5f }),

        // 援護
        new SkillDefinition(SkillType.Salvo, SkillGroup.Assist, "斉射", "0.5秒ごとに、敵を追う弾を4発ずつ放つ。", Icon("multi_shot"), EffectTone.Bullet,
            ASSIST_DURATION, Assists: true),
        new SkillDefinition(SkillType.Bombard, SkillGroup.Assist, "爆撃", "1秒ごとに、敵が最も集まっている場所へ爆弾を落とす。", Icon("blast"), EffectTone.Blast,
            ASSIST_DURATION, Assists: true),
        new SkillDefinition(SkillType.Sweep, SkillGroup.Assist, "旋光", "光線が船のまわりを回り、中くらいの距離までの敵を薙ぎ払う。", Icon("sweep"), EffectTone.Beam,
            ASSIST_DURATION, Assists: true),
        new SkillDefinition(SkillType.Wingmen, SkillGroup.Assist, "僚機", "4機の僚機が、砲台と同じ武器で旋回しながら攻撃する。\n最後の1秒で敵に突撃して爆発する。", Icon("wingmen"), EffectTone.Bullet,
            ASSIST_DURATION, Assists: true),
        new SkillDefinition(SkillType.Sentry, SkillGroup.Assist, "防衛機", "2門の小型砲が船のまわりに付き、近くの敵を撃つ。", Icon("sentry"), EffectTone.Guard,
            Assists: true),
        new SkillDefinition(SkillType.Retaliate, SkillGroup.Assist, "報復", "攻撃を受けるたびに、衝撃波を放つ。", Icon("retaliate"), EffectTone.Attack,
            Assists: true),

        // 守り・支援
        new SkillDefinition(SkillType.Guard, SkillGroup.Support, "堅守", "受けるダメージが40%減る。", Icon("ship_def"), EffectTone.Guard,
            Buff: new() { DamageCut = 0.4f }),
        new SkillDefinition(SkillType.Regenerate, SkillGroup.Support, "再生", "毎秒HPが12ずつ回復する。\n満タンなら、余りが追加HPになる。", Icon("regen"), EffectTone.Repair,
            10f, Buff: new() { Regen = 12f }, Extendable: false),
        new SkillDefinition(SkillType.Drain, SkillGroup.Support, "吸命", "与えたダメージの12%だけ、HPが回復する。", Icon("vampire"), EffectTone.Repair,
            Buff: new() { Drain = 0.12f }),
        new SkillDefinition(SkillType.Shell, SkillGroup.Support, "外殻", "8秒で消える追加HPを120得る。\n攻撃は追加HPが先に受ける。", Icon("shell"), EffectTone.Guard,
            Duration: 0f, Shell: 120f),
        new SkillDefinition(SkillType.Slowdown, SkillGroup.Support, "鈍化", "船のまわりで、敵と敵の弾が60%遅くなる。", Icon("slow"), EffectTone.Freeze,
            ASSIST_DURATION, Buff: new() { Slow = 0.6f }, Assists: true),
        new SkillDefinition(SkillType.Barricade, SkillGroup.Support, "増幅バリケード", "砲台の前にシールドを置く。\n受けるダメージが25%減り、砲台の威力が25%上がる。", Icon("shield"), EffectTone.Guard,
            Buff: new() { DamageCut = 0.25f, TurretAtk = 0.25f, Shield = ShieldForm.Barricade }, ButtonLabel: "増幅\nバリケード"),
        new SkillDefinition(SkillType.Salvage, SkillGroup.Support, "回収", "倒した敵から、リペアコアが出やすくなる（確率+15%）。", Icon("emergency"), EffectTone.Repair,
            10f, Buff: new() { Bonus = new() { RepairDropRate = 0.15f } }, Cooldown: 30f),
    };

    private static readonly Dictionary<SkillType, SkillDefinition> _byType = All.ToDictionary(d => d.Type);

    /// <summary>
    /// 種類から定義を取得する
    /// </summary>
    public static SkillDefinition Get(SkillType type) =>
        _byType.TryGetValue(type, out SkillDefinition? def)
            ? def
            : throw new ArgumentOutOfRangeException(nameof(type), type, "未定義のスキル");

    /// <summary>
    /// 分類の表示名
    /// </summary>
    public static string GroupName(SkillGroup group) => group switch
    {
        SkillGroup.Attack => "攻撃",
        SkillGroup.Status => "状態異常",
        SkillGroup.Assist => "援護",
        SkillGroup.Support => "守り・支援",
        _ => "",
    };

    private static string Icon(string name) => $"res://assets/icons/ui/skill_{name}.tres";
}
