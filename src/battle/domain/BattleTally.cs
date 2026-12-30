namespace EternalJourney.Battle.Domain;

using System;
using System.Collections.Generic;
using System.Linq;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Progress;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Save;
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
    /// 武器によらない（毒・誘爆・SP などの）ダメージ
    /// </summary>
    private readonly Dictionary<DamageKind, float> _byKind = new();

    private int _synergyCount;

    private float _synergyDamage;

    private const string POISON_ICON = "res://assets/icons/ui/skill_venom.tres";

    private const string BLAST_ICON = "res://assets/icons/ui/skill_chain.tres";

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

    public void SynergyTriggered(SynergyType synergy)
    {
        _synergyCount++;
        Add(CodexCatalog.IdOf(synergy), 1);
    }

    /// <summary>
    /// 与えたダメージを数える（倒しきった後の余りは数えない）
    /// </summary>
    /// <param name="kind">ダメージの種類</param>
    /// <param name="weapon">当てた武器（なければ種類ごとに数える）</param>
    /// <param name="remaining">当たる前の敵の耐久</param>
    /// <param name="damage">計算上のダメージ</param>
    /// <param name="synergyRate">相乗効果の倍率（起きていなければ 1）</param>
    public void Damaged(DamageKind kind, WeaponType? weapon, float remaining, float damage, float synergyRate)
    {
        float dealt = Math.Clamp(damage, 0f, Math.Max(0f, remaining));
        if (weapon is WeaponType type)
        {
            _byWeapon[type] = _byWeapon.GetValueOrDefault(type) + dealt;
        }
        else
        {
            _byKind[kind] = _byKind.GetValueOrDefault(kind) + dealt;
        }
        // 破裂は丸ごと、倍率の付いた攻撃は、相乗効果がなくても与えられていた分を除いて数える
        _synergyDamage += kind == DamageKind.Burst ? dealt : dealt - Math.Min(dealt, damage / synergyRate);
    }

    /// <summary>
    /// 与えたダメージの内訳（多い順）
    /// </summary>
    public DamageReport Report()
    {
        // SP の爆発と衝撃波は1行にまとめる。武器の分からない弾（ハッキングした敵の弾など）は載せない
        float sp = _byKind.GetValueOrDefault(DamageKind.Sp) + _byKind.GetValueOrDefault(DamageKind.Explosion);
        IEnumerable<DamageShare> shares = _byWeapon
            .Select(pair => new DamageShare(WeaponCatalog.Get(pair.Key).Name, WeaponCatalog.Get(pair.Key).IconPath, pair.Value, IsWeapon: true))
            .Append(new DamageShare("毒", POISON_ICON, _byKind.GetValueOrDefault(DamageKind.Poison), IsWeapon: false))
            .Append(new DamageShare("敵の誘爆", BLAST_ICON, _byKind.GetValueOrDefault(DamageKind.ChainBlast), IsWeapon: false))
            .Append(new DamageShare("SP スキル", SP_ICON, sp, IsWeapon: false));
        return new DamageReport(
            shares.Where(share => share.Damage > 0f).OrderByDescending(share => share.Damage).ToArray(), _synergyCount, _synergyDamage);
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
