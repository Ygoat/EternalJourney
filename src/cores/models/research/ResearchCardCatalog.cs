namespace EternalJourney.Cores.Models.Research;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

/// <summary>
/// 研究カードの定義
/// </summary>
/// <param name="Type">種類</param>
/// <param name="Target">強化対象</param>
/// <param name="Name">表示名</param>
/// <param name="DescriptionFormat">効果説明の書式（{0} に効果量が入る）</param>
/// <param name="Values">レアリティ別の効果量（Common, Rare, Epic, Legendary の順。進化カードは空）</param>
/// <param name="MinRarity">出現する最低レアリティ</param>
public sealed partial record ResearchCardDefinition(
    ResearchCardType Type,
    ResearchTarget Target,
    string Name,
    string DescriptionFormat,
    float[] Values,
    ResearchRarity MinRarity = ResearchRarity.Common
)
{
    /// <summary>
    /// レアリティに応じた効果量
    /// </summary>
    public float ValueOf(ResearchRarity rarity) => Values[(int)rarity];

    /// <summary>
    /// 小さく並べるときの絵（種類ごとに違う）
    /// </summary>
    public string IconPath => ResearchCardCatalog.IconOf(Type);

    /// <summary>
    /// 効果説明文
    /// </summary>
    public string Describe(ResearchRarity rarity) =>
        Values.Length == 0 ? DescriptionFormat : string.Format(DescriptionFormat, ValueOf(rarity));

    /// <summary>
    /// 効果量だけの表記（"+20%" など。カードに大きく出す。数値のない進化カードは空）
    /// </summary>
    public string DescribeValue(ResearchRarity rarity) =>
        Values.Length == 0 ? "" : string.Format(ValuePattern().Match(DescriptionFormat).Groups[1].Value, ValueOf(rarity));

    /// <summary>
    /// 効果量を除いた説明文
    /// </summary>
    public string DescribeSubject() => ValuePattern().Replace(DescriptionFormat, "");

    /// <summary>
    /// 書式の中の、符号・数値・単位
    /// </summary>
    [GeneratedRegex(@"\s*([+-]\{0\}[%秒]?)")]
    private static partial Regex ValuePattern();
}

/// <summary>
/// 研究カードのマスタ（効果量・出現率）
/// </summary>
public static class ResearchCardCatalog
{
    /// <summary>
    /// レアリティ別の出現重み（Common, Rare, Epic, Legendary の順）
    /// </summary>
    public static readonly IReadOnlyList<float> RarityWeights = new[] { 60f, 25f, 12f, 3f };

    /// <summary>
    /// 抽選で出るカードの定義
    /// </summary>
    public static readonly IReadOnlyList<ResearchCardDefinition> All = new[]
    {
        new ResearchCardDefinition(ResearchCardType.AtkUp, ResearchTarget.Weapon, "攻撃力増強",
            "全ダメージ +{0}%", new[] { 10f, 20f, 35f, 60f }),
        new ResearchCardDefinition(ResearchCardType.FireRateUp, ResearchTarget.Weapon, "連射強化",
            "射撃・照射間隔 -{0}%", new[] { 8f, 15f, 25f, 40f }),
        new ResearchCardDefinition(ResearchCardType.MultiShot, ResearchTarget.Weapon, "多連射",
            "同時に撃つ弾 +{0}", new[] { 0f, 0f, 1f, 2f }, ResearchRarity.Epic),
        new ResearchCardDefinition(ResearchCardType.PierceUp, ResearchTarget.Weapon, "貫通強化",
            "弾の貫通 +{0}", new[] { 1f, 2f, 3f, 5f }),
        new ResearchCardDefinition(ResearchCardType.ReachUp, ResearchTarget.Weapon, "射程延長",
            "レーザー・放射の射程 +{0}%", new[] { 10f, 20f, 35f, 60f }),
        new ResearchCardDefinition(ResearchCardType.ShipDefUp, ResearchTarget.Ship, "装甲強化",
            "船の防御 +{0}", new[] { 5f, 10f, 18f, 30f }),
        new ResearchCardDefinition(ResearchCardType.ShipMaxHpUp, ResearchTarget.Ship, "船体拡張",
            "最大HP +{0}（同量回復）", new[] { 50f, 100f, 180f, 300f }),
        new ResearchCardDefinition(ResearchCardType.CooldownDown, ResearchTarget.Skill, "冷却短縮",
            "スキルの待ち時間 -{0}%", new[] { 5f, 10f, 18f, 30f }),
        new ResearchCardDefinition(ResearchCardType.BuffDurationUp, ResearchTarget.Skill, "効果延長",
            "バフの持続時間 +{0}秒", new[] { 1f, 2f, 4f, 7f }),
        new ResearchCardDefinition(ResearchCardType.HealUp, ResearchTarget.Skill, "回復強化",
            "スキルの回復量 +{0}%", new[] { 10f, 20f, 35f, 60f }),
        new ResearchCardDefinition(ResearchCardType.SpGainUp, ResearchTarget.SP, "SP効率",
            "エナジーコアのSP +{0}%", new[] { 10f, 20f, 35f, 60f }),
        new ResearchCardDefinition(ResearchCardType.SpDamageUp, ResearchTarget.SP, "SP威力",
            "SPスキルのダメージ +{0}%", new[] { 20f, 40f, 70f, 120f }),
        new ResearchCardDefinition(ResearchCardType.BulletSizeUp, ResearchTarget.Weapon, "大口径化",
            "弾のサイズ +{0}%", new[] { 15f, 30f, 50f, 80f }),
        new ResearchCardDefinition(ResearchCardType.ReloadUp, ResearchTarget.Weapon, "装填高速化",
            "リロード・停止時間 -{0}%", new[] { 10f, 18f, 28f, 40f }),
        new ResearchCardDefinition(ResearchCardType.ScrapRangeUp, ResearchTarget.Ship, "回収範囲拡大",
            "回収パルスの範囲 +{0}%", new[] { 15f, 30f, 50f, 80f }),
        new ResearchCardDefinition(ResearchCardType.CritUp, ResearchTarget.Weapon, "急所解析",
            "会心率（威力2倍） +{0}%", new[] { 5f, 10f, 16f, 25f }),
        new ResearchCardDefinition(ResearchCardType.BossDamageUp, ResearchTarget.Weapon, "対艦戦術",
            "ボスへのダメージ +{0}%", new[] { 10f, 18f, 30f, 50f }),
        new ResearchCardDefinition(ResearchCardType.BlastRadiusUp, ResearchTarget.Weapon, "爆風拡大",
            "自分の爆発の範囲 +{0}%", new[] { 10f, 20f, 32f, 50f }),
        new ResearchCardDefinition(ResearchCardType.PoisonUp, ResearchTarget.Weapon, "反応触媒",
            "状態異常の威力 +{0}%", new[] { 30f, 60f, 100f, 160f }),
        new ResearchCardDefinition(ResearchCardType.StatusDurationUp, ResearchTarget.Weapon, "蓄積促進",
            "状態異常の蓄積 +{0}%", new[] { 15f, 30f, 50f, 80f }),
        new ResearchCardDefinition(ResearchCardType.ChainBlastUp, ResearchTarget.Weapon, "誘爆増幅",
            "敵の誘爆の威力 +{0}%", new[] { 40f, 80f, 130f, 200f }),
        new ResearchCardDefinition(ResearchCardType.LastStand, ResearchTarget.Ship, "逆境",
            "HP半分以下の威力 +{0}%", new[] { 15f, 30f, 50f, 80f }),
        new ResearchCardDefinition(ResearchCardType.KillHealUp, ResearchTarget.Ship, "残骸吸収",
            "リペアコアが出る確率 +{0}%", new[] { 3f, 6f, 10f, 16f }),
        new ResearchCardDefinition(ResearchCardType.ScrapGainUp, ResearchTarget.Ship, "精錬効率",
            "スクラップの量 +{0}%", new[] { 10f, 20f, 35f, 60f }),
    };

    /// <summary>
    /// 進化カードの定義（出る条件は EvolutionCatalog）
    /// </summary>
    public static readonly IReadOnlyList<ResearchCardDefinition> Evolutions = new[]
    {
        new ResearchCardDefinition(ResearchCardType.OmniShot, ResearchTarget.Weapon, "全方位射撃",
            $"弾が{EvolutionCatalog.OMNI_SHOT_EVERY}回に1回 全方位にも飛ぶ", Array.Empty<float>(), ResearchRarity.Evolution),
        new ResearchCardDefinition(ResearchCardType.SplitBlast, ResearchTarget.Weapon, "分裂爆発",
            $"爆発弾が小さな爆発{EvolutionCatalog.SPLIT_COUNT}つに分かれる", Array.Empty<float>(), ResearchRarity.Evolution),
        new ResearchCardDefinition(ResearchCardType.BranchBeam, ResearchTarget.Weapon, "分岐レーザー",
            $"レーザーが近くの敵{EvolutionCatalog.BRANCH_COUNT}体へ枝分かれ", Array.Empty<float>(), ResearchRarity.Evolution),
        new ResearchCardDefinition(ResearchCardType.RingSpray, ResearchTarget.Weapon, "全周放射",
            "放射が全方向に広がる", Array.Empty<float>(), ResearchRarity.Evolution),
        new ResearchCardDefinition(ResearchCardType.ChainLightning, ResearchTarget.Weapon, "連鎖電撃",
            $"弾が当たると ときどき{EvolutionCatalog.CHAIN_COUNT}体へ稲妻が走る", Array.Empty<float>(), ResearchRarity.Evolution),
        new ResearchCardDefinition(ResearchCardType.Plague, ResearchTarget.Weapon, "腐食の連鎖",
            "腐食した敵を倒すと まわりへ腐食が広がる", Array.Empty<float>(), ResearchRarity.Evolution),
    };

    private static readonly Dictionary<ResearchCardType, ResearchCardDefinition> _byType =
        All.Concat(Evolutions).ToDictionary(d => d.Type);

    /// <summary>
    /// 種類から定義を取得する
    /// </summary>
    public static ResearchCardDefinition Get(ResearchCardType type) =>
        _byType.TryGetValue(type, out ResearchCardDefinition? def)
            ? def
            : throw new ArgumentOutOfRangeException(nameof(type), type, "未定義の研究カード");

    /// <summary>
    /// レアリティの表記
    /// </summary>
    public static string RarityLabel(ResearchRarity rarity) => rarity switch
    {
        ResearchRarity.Common => "C",
        ResearchRarity.Rare => "R",
        ResearchRarity.Epic => "E",
        ResearchRarity.Legendary => "L",
        ResearchRarity.Evolution => "進化",
        _ => "?",
    };

    /// <summary>
    /// 種類ごとの絵の名前。同じ働きのスキル・SPと絵をそろえ、種類どうしでは重ねない
    /// </summary>
    private static readonly Dictionary<ResearchCardType, string> _icons = new()
    {
        [ResearchCardType.AtkUp] = "skill_weapon_atk",
        [ResearchCardType.FireRateUp] = "skill_weapon_spd",
        [ResearchCardType.MultiShot] = "skill_multi_shot",
        [ResearchCardType.PierceUp] = "skill_bullet_spd",
        [ResearchCardType.ReachUp] = "skill_long_range",
        [ResearchCardType.ShipDefUp] = "armor",
        [ResearchCardType.ShipMaxHpUp] = "hull",
        [ResearchCardType.CooldownDown] = "sp_refresh",
        [ResearchCardType.BuffDurationUp] = "sp_overclock",
        [ResearchCardType.HealUp] = "skill_heal",
        [ResearchCardType.SpGainUp] = "skill_sp_charge",
        [ResearchCardType.SpDamageUp] = "sp_big_damage",
        [ResearchCardType.BulletSizeUp] = "skill_big_shot",
        [ResearchCardType.ReloadUp] = "skill_reload",
        [ResearchCardType.ScrapRangeUp] = "magnet",
        [ResearchCardType.CritUp] = "skill_critical",
        [ResearchCardType.BossDamageUp] = "skill_boss",
        [ResearchCardType.BlastRadiusUp] = "skill_blast",
        [ResearchCardType.PoisonUp] = "skill_venom",
        [ResearchCardType.StatusDurationUp] = "sp_stun",
        [ResearchCardType.ChainBlastUp] = "skill_chain",
        [ResearchCardType.LastStand] = "skill_last_stand",
        [ResearchCardType.KillHealUp] = "skill_emergency",
        [ResearchCardType.ScrapGainUp] = "skill_scrap",
        [ResearchCardType.OmniShot] = "skill_evolve_shot",
        [ResearchCardType.SplitBlast] = "sp_carpet",
        [ResearchCardType.BranchBeam] = "skill_evolve_beam",
        [ResearchCardType.RingSpray] = "sp_solar",
        [ResearchCardType.ChainLightning] = "sp_thunder",
        [ResearchCardType.Plague] = "sp_plague",
    };

    /// <summary>
    /// 種類ごとの絵（テクスチャのパス）
    /// </summary>
    public static string IconOf(ResearchCardType type) => $"res://assets/icons/ui/{_icons[type]}.tres";

    /// <summary>
    /// 強化対象のアイコン（テクスチャのパス）
    /// </summary>
    public static string TargetIcon(ResearchTarget target) => target switch
    {
        ResearchTarget.Ship => "res://assets/icons/ui/target_ship.tres",
        ResearchTarget.Weapon => "res://assets/icons/ui/target_weapon.tres",
        ResearchTarget.Skill => "res://assets/icons/ui/target_skill.tres",
        ResearchTarget.SP => "res://assets/icons/ui/target_sp.tres",
        _ => "res://assets/icons/ui/target_ship.tres",
    };

    /// <summary>
    /// 強化対象の表記
    /// </summary>
    public static string TargetLabel(ResearchTarget target) => target switch
    {
        ResearchTarget.Ship => "SHIP",
        ResearchTarget.Weapon => "WEAPON",
        ResearchTarget.Skill => "SKILL",
        ResearchTarget.SP => "SP",
        _ => "",
    };
}
