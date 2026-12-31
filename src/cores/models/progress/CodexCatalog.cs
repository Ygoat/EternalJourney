namespace EternalJourney.Cores.Models.Progress;

using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// 図鑑の分類
/// </summary>
public enum CodexKind
{
    Enemy,
    Boss,
    Weapon,
    Card,
}

/// <summary>
/// 図鑑の1項目
/// </summary>
/// <param name="Id">セーブに残す名前（武器は ProgressCatalog の名前）</param>
/// <param name="Kind">分類</param>
/// <param name="Name">名前</param>
/// <param name="Trait">特徴を表す短い言葉</param>
/// <param name="Description">説明文</param>
/// <param name="IconPath">絵</param>
/// <param name="Hint">まだ載っていないときに出す手がかり</param>
public sealed record CodexEntry(
    string Id, CodexKind Kind, string Name, string Trait, string Description, string IconPath, string Hint);

/// <summary>
/// 図鑑のマスタ（内容はそれぞれのカタログから集める）
/// </summary>
public static class CodexCatalog
{
    public static string IdOf(EnemyKind kind) => $"Enemy.{kind}";

    public static string IdOf(BossKind kind) => $"Boss.{kind}";

    public static string IdOf(ResearchCardType type) => $"Card.{type}";

    /// <summary>
    /// 状態異常の掛け合わせの記録名（図鑑には載せず、実績だけが使う）
    /// </summary>
    public static string IdOf(StatusReaction reaction) => $"Reaction.{reaction}";

    /// <summary>
    /// すべての項目（図鑑の並び順）
    /// </summary>
    public static readonly IReadOnlyList<CodexEntry> All = Build();

    /// <summary>
    /// 試合の記録に残してよい名前（武器は解放の状態から分かるので記録しない）
    /// </summary>
    private static readonly HashSet<string> _recordable = All
        .Where(entry => entry.Kind != CodexKind.Weapon)
        .Select(entry => entry.Id)
        .Concat(StatusReactions.All.Select(def => IdOf(def.Reaction)))
        .ToHashSet();

    public static bool IsRecordable(string id) => _recordable.Contains(id);

    /// <summary>
    /// 分類に属する項目
    /// </summary>
    public static IReadOnlyList<CodexEntry> Of(CodexKind kind) => All.Where(entry => entry.Kind == kind).ToArray();

    private static CodexEntry[] Build()
    {
        var entries = new List<CodexEntry>();
        entries.AddRange(EnemyCatalog.All.Select(enemy => new CodexEntry(
            IdOf(enemy.Kind), CodexKind.Enemy, enemy.Name, enemy.Trait, enemy.Description, enemy.IconPath,
            $"脅威 LV {EnemyWave.AppearLevel(enemy.Kind) + 1} ごろから現れる。倒すと載る")));
        entries.AddRange(StageCatalog.All.SelectMany(stage => stage.Bosses, (stage, boss) => (Stage: stage, Boss: EnemyCatalog.Get(boss))).Select(pair => new CodexEntry(
            IdOf(pair.Boss.Kind), CodexKind.Boss, pair.Boss.Name, pair.Boss.Trait,
            $"{pair.Stage.Name}のボス。{pair.Boss.Description}", pair.Boss.IconPath,
            $"「{pair.Stage.Name}」で待ち構えている")));
        entries.AddRange(WeaponCatalog.All.Select(weapon => new CodexEntry(
            ProgressCatalog.IdOf(weapon.Type), CodexKind.Weapon, weapon.Name, weapon.Trait, DescribeWeapon(weapon), weapon.IconPath,
            "格納庫（Hangar）で解放すると載る")));
        entries.AddRange(ResearchCardCatalog.All.Concat(ResearchCardCatalog.Evolutions).Select(card => new CodexEntry(
            IdOf(card.Type), CodexKind.Card, card.Name, ResearchCardCatalog.TargetLabel(card.Target), DescribeCard(card),
            card.IconPath,
            EvolutionCatalog.Find(card.Type) is null
                ? "研究で選ぶと載る"
                : $"同じ系統の研究カードを{EvolutionCatalog.FIRST_CARDS}枚集めると現れる進化")));
        return entries.ToArray();
    }

    private static string DescribeWeapon(WeaponDefinition weapon)
    {
        string partners = WeaponReactions.PartnerText(weapon.Type);
        return partners.Length > 0 ? $"{weapon.Description}\n{partners}" : weapon.Description;
    }

    /// <summary>
    /// 効果の幅（いちばん低いレアリティからレジェンドまで）
    /// </summary>
    private static string DescribeCard(ResearchCardDefinition card) => card.Stages != null
        ? $"{card.DescriptionFormat}\n最高段階: {card.DescribeStage(EvolutionCatalog.MAX_STAGE)}"
        : $"{card.Describe(card.MinRarity)}\nレジェンド: {card.Describe(ResearchRarity.Legendary)}";
}
