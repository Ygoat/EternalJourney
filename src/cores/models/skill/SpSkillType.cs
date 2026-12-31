namespace EternalJourney.Cores.Models.Skill;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Status;

/// <summary>
/// SPスキルの種類（セーブには名前で残すので、名前は変えない。前の版の名前は LegacySkills が今のものに読み替える）
/// </summary>
public enum SpSkillType
{
    // 攻撃

    /// <summary>殲滅</summary>
    Annihilate,

    /// <summary>全開</summary>
    FullBurst,

    // 状態異常

    /// <summary>疫災</summary>
    Pestilence,

    /// <summary>業火</summary>
    Hellfire,

    /// <summary>絶零</summary>
    AbsoluteZero,

    /// <summary>雷霆</summary>
    Thunderclap,

    /// <summary>崩甲</summary>
    Sunder,

    /// <summary>支配</summary>
    Dominate,

    // 守り・支援

    /// <summary>要塞</summary>
    Fortress,

    /// <summary>総動員</summary>
    Mobilize,

    /// <summary>継戦</summary>
    Sustain,
}

/// <summary>
/// SPスキルの分類（選択画面のタブ）
/// </summary>
public enum SpSkillGroup
{
    Attack,
    Status,
    Boost,
}

/// <summary>
/// 衝撃波（船から広がり、触れた敵に1回ずつ当たる）
/// </summary>
/// <param name="Damage">ダメージ</param>
/// <param name="Forces">Lv3 にする状態異常（なければ null。長さは StatusConfig.json にある）</param>
public sealed record SpBurst(float Damage = 0f, StatusElement? Forces = null);

/// <summary>
/// SPスキルの定義
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Group">分類</param>
/// <param name="Name">表示名</param>
/// <param name="Description">説明文</param>
/// <param name="IconPath">アイコン（テクスチャのパス）</param>
/// <param name="Tone">効果の系統（アイコンと衝撃波の色）</param>
/// <param name="Burst">衝撃波（なければ null）</param>
/// <param name="Buff">時間で切れる効果</param>
/// <param name="BuffDuration">時間で切れる効果の長さ（秒）</param>
/// <param name="MobilizeRuns">装備中のスキルを、待ち時間に関係なく続けて発動する回数</param>
public sealed record SpSkillDefinition(
    SpSkillType Type,
    SpSkillGroup Group,
    string Name,
    string Description,
    string IconPath,
    EffectTone Tone,
    SpBurst? Burst = null,
    BattleBuff Buff = default,
    float BuffDuration = 0f,
    int MobilizeRuns = 0)
{
    /// <summary>
    /// 敵1体に与えるダメージ
    /// </summary>
    public float Damage => Burst?.Damage ?? 0f;
}

/// <summary>
/// SPスキルのマスタ（仕様は docs/SKILL一覧.md。威力と倍率は仮の値）
/// </summary>
public static class SpSkillCatalog
{
    /// <summary>
    /// 選択可能なSPスキル（選択画面の並び順）
    /// </summary>
    public static readonly IReadOnlyList<SpSkillDefinition> All = new[]
    {
        // 攻撃
        new SpSkillDefinition(SpSkillType.Annihilate, SpSkillGroup.Attack, "殲滅",
            "画面内のすべての敵に、250の大ダメージを与える", Icon("big_damage"), EffectTone.Attack, new SpBurst(250f)),
        new SpSkillDefinition(SpSkillType.FullBurst, SpSkillGroup.Attack, "全開",
            "8秒間、すべての砲台の射程が50%伸び、発射レートが2倍になる", Icon("overclock"), EffectTone.Rapid,
            Buff: new() { Range = 0.5f, FireRate = 1f }, BuffDuration: 8f),

        // 状態異常
        Forcing(SpSkillType.Pestilence, "疫災", StatusElement.Corrosion, "plague", EffectTone.Poison),
        Forcing(SpSkillType.Hellfire, "業火", StatusElement.Burn, "solar", EffectTone.Blast),
        Forcing(SpSkillType.AbsoluteZero, "絶零", StatusElement.Freeze, "zero", EffectTone.Freeze),
        Forcing(SpSkillType.Thunderclap, "雷霆", StatusElement.Shock, "thunder", EffectTone.Spark),
        Forcing(SpSkillType.Sunder, "崩甲", StatusElement.ArmorBreak, "shatter", EffectTone.Attack),
        new SpSkillDefinition(SpSkillType.Dominate, SpSkillGroup.Status, "支配",
            "すべての敵を「掌握」Lv3にし、5秒間（ボスは2.5秒）同士討ちさせる", Icon("hack"), EffectTone.Disrupt,
            new SpBurst(Forces: StatusElement.Control)),

        // 守り・支援
        new SpSkillDefinition(SpSkillType.Fortress, SpSkillGroup.Boost, "要塞",
            "10秒間、巨大なシールドで船を覆う。受けるダメージが60%減り、砲台の威力が50%上がる", Icon("fortress"), EffectTone.Guard,
            Buff: new() { DamageCut = 0.6f, TurretAtk = 0.5f, Shield = ShieldForm.Dome }, BuffDuration: 10f),
        new SpSkillDefinition(SpSkillType.Mobilize, SpSkillGroup.Boost, "総動員",
            "装備中の4つのスキルを、待ち時間に関係なく、すべて2回続けて発動する", Icon("refresh"), EffectTone.Supply, MobilizeRuns: 2),
        new SpSkillDefinition(SpSkillType.Sustain, SpSkillGroup.Boost, "継戦",
            "15秒間、リロードとオーバーヒートで撃てない時間が60%短くなる", Icon("ammo"), EffectTone.Rapid,
            Buff: new() { Bonus = new() { LockTimeReduction = 0.6f } }, BuffDuration: 15f),
    };

    private static readonly Dictionary<SpSkillType, SpSkillDefinition> _byType = All.ToDictionary(d => d.Type);

    /// <summary>
    /// 種類から定義を取得する
    /// </summary>
    public static SpSkillDefinition Get(SpSkillType type) =>
        _byType.TryGetValue(type, out SpSkillDefinition? def)
            ? def
            : throw new ArgumentOutOfRangeException(nameof(type), type, "未定義のSPスキル");

    /// <summary>
    /// 分類の表示名
    /// </summary>
    public static string GroupName(SpSkillGroup group) => group switch
    {
        SpSkillGroup.Attack => "攻撃",
        SpSkillGroup.Status => "状態異常",
        SpSkillGroup.Boost => "守り・支援",
        _ => "",
    };

    private static string Icon(string name) => $"res://assets/icons/ui/sp_{name}.tres";

    /// <summary>
    /// すべての敵の状態異常を Lv3 にする SP
    /// </summary>
    private static SpSkillDefinition Forcing(SpSkillType type, string name, StatusElement element, string icon, EffectTone tone) =>
        new(type, SpSkillGroup.Status, name,
            $"すべての敵を「{StatusElements.NameOf(element)}」Lv3にする。8秒間（ボスは4秒）続く", Icon(icon), tone, new SpBurst(Forces: element));
}
