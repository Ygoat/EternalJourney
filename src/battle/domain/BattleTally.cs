namespace EternalJourney.Battle.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;

/// <summary>
/// 1試合の間に会ったもの・起こしたことの数え役（図鑑と実績の元になる）
/// </summary>
public class BattleTally
{
    private readonly Dictionary<string, int> _counts = new();

    /// <summary>
    /// 武器ごとに与えたダメージ
    /// </summary>
    private readonly Dictionary<WeaponType, float> _byWeapon = new();

    /// <summary>
    /// 武器によらない（誘爆・SP などの）ダメージ
    /// </summary>
    private readonly Dictionary<DamageKind, float> _byKind = new();

    /// <summary>
    /// 状態異常ごとのダメージ
    /// </summary>
    private readonly Dictionary<StatusElement, float> _byElement = new();

    /// <summary>
    /// 掛け合わせごとのダメージ
    /// </summary>
    private readonly Dictionary<StatusReaction, float> _byReaction = new();

    private int _reactionCount;

    private float _reactionDamage;

    /// <summary>
    /// 掛け合わせのアイコン
    /// </summary>
    private const string REACTION_ICON = "res://assets/icons/ui/sp_shatter.tres";

    private const string BLAST_ICON = "res://assets/icons/ui/skill_chain.tres";

    private const string SKILL_ICON = "res://assets/icons/ui/skill_wingmen.tres";

    private const string ESCORT_ICON = "res://assets/icons/ui/skill_escort.tres";

    private const string SP_ICON = "res://assets/icons/ui/sp_big_damage.tres";

    /// <summary>
    /// 倒した敵を数える（ボスとボスの部位は、種類を持たないので数えない）
    /// </summary>
    public void EnemyDestroyed(IBaseEnemy enemy)
    {
        if (enemy.Species is EnemyKind kind)
        {
            Add(CodexCatalog.IdOf(kind), 1);
        }
    }

    /// <summary>
    /// ボスに会った（倒せなくても図鑑には載る）
    /// </summary>
    public void BossMet(BossKind boss) => Add(CodexCatalog.IdOf(boss), 0);

    public void BossDefeated(BossKind boss) => Add(CodexCatalog.IdOf(boss), 1);

    public void ReactionTriggered(StatusReaction reaction)
    {
        _reactionCount++;
        Add(CodexCatalog.IdOf(reaction), 1);
    }

    /// <summary>
    /// 与えたダメージを数える（倒しきった後の余りは数えない）
    /// </summary>
    /// <param name="kind">ダメージの種類</param>
    /// <param name="weapon">当てた武器（なければ種類ごとに数える。僚機の武器はスキルに数える）</param>
    /// <param name="remaining">当たる前の敵の耐久</param>
    /// <param name="damage">計算上のダメージ</param>
    /// <param name="boost">粉砕と停止で増えた倍率（起きていなければ 1）</param>
    /// <returns>実際に与えたダメージ</returns>
    public float Damaged(DamageKind kind, WeaponSource? weapon, float remaining, float damage, float boost)
    {
        float dealt = Dealt(remaining, damage);
        if (weapon is { BySkill: false } source)
        {
            _byWeapon[source.Type] = _byWeapon.GetValueOrDefault(source.Type) + dealt;
        }
        else
        {
            kind = weapon == null ? kind : DamageKind.Skill;
            _byKind[kind] = _byKind.GetValueOrDefault(kind) + dealt;
        }
        _reactionDamage += Extra(dealt, damage, boost);
        return dealt;
    }

    /// <summary>
    /// 掛け合わせの倍率がなければ、与えられなかった分
    /// </summary>
    private static float Extra(float dealt, float damage, float boost) => dealt - Math.Min(dealt, damage / boost);

    /// <summary>
    /// 状態異常・掛け合わせで与えたダメージを数える
    /// </summary>
    /// <param name="status">ダメージの出どころ</param>
    /// <param name="remaining">受ける前の敵の耐久</param>
    /// <param name="damage">計算上のダメージ</param>
    /// <param name="boost">掛け合わせで増えた倍率（増えていなければ 1）</param>
    /// <returns>実際に与えたダメージ</returns>
    public float Damaged(StatusDamage status, float remaining, float damage, float boost = 1f)
    {
        float dealt = Dealt(remaining, damage);
        if (status.Reaction is StatusReaction reaction)
        {
            _byReaction[reaction] = _byReaction.GetValueOrDefault(reaction) + dealt;
            _reactionDamage += dealt;
        }
        else if (status.Element is StatusElement element)
        {
            _byElement[element] = _byElement.GetValueOrDefault(element) + dealt;
            _reactionDamage += Extra(dealt, damage, boost);
        }
        return dealt;
    }

    private static float Dealt(float remaining, float damage) => Math.Clamp(damage, 0f, Math.Max(0f, remaining));

    /// <summary>
    /// 与えたダメージの内訳（多い順）
    /// </summary>
    public DamageReport Report()
    {
        // SP の爆発と衝撃波は1行にまとめる。武器の分からない弾（混乱した敵の弾など）は載せない
        float sp = _byKind.GetValueOrDefault(DamageKind.Sp) + _byKind.GetValueOrDefault(DamageKind.Explosion);
        IEnumerable<DamageShare> shares = _byWeapon
            .Select(pair => new DamageShare(WeaponCatalog.Get(pair.Key).Name, WeaponCatalog.Get(pair.Key).IconPath, pair.Value, IsWeapon: true))
            .Concat(_byElement.Select(pair => new DamageShare(StatusElements.NameOf(pair.Key), StatusElements.IconPathOf(pair.Key), pair.Value, IsWeapon: false)))
            .Concat(_byReaction.Select(pair => new DamageShare(StatusReactions.Get(pair.Key).Name, REACTION_ICON, pair.Value, IsWeapon: false)))
            .Append(new DamageShare("敵の誘爆", BLAST_ICON, _byKind.GetValueOrDefault(DamageKind.ChainBlast), IsWeapon: false))
            .Append(new DamageShare("スキルの援護", SKILL_ICON, _byKind.GetValueOrDefault(DamageKind.Skill), IsWeapon: false))
            .Append(new DamageShare("護衛機・刃輪", ESCORT_ICON, _byKind.GetValueOrDefault(DamageKind.Escort), IsWeapon: false))
            .Append(new DamageShare("SP スキル", SP_ICON, sp, IsWeapon: false));
        return new DamageReport(
            shares.Where(share => share.Damage > 0f).OrderByDescending(share => share.Damage).ToArray(), _reactionCount, _reactionDamage);
    }

    /// <summary>
    /// 取ったカードも含めた、この試合の記録
    /// </summary>
    public IReadOnlyDictionary<string, int> With(IReadOnlyList<AcquiredCard> cards)
    {
        var counts = new Dictionary<string, int>(_counts);
        foreach (IGrouping<ResearchCardType, AcquiredCard> group in cards.GroupBy(card => card.Type))
        {
            counts[CodexCatalog.IdOf(group.Key)] = group.Sum(card => card.Count);
        }
        return counts;
    }

    private void Add(string id, int count) => _counts[id] = _counts.GetValueOrDefault(id) + count;
}
