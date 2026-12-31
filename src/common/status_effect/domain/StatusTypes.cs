namespace EternalJourney.Common.StatusEffect.Domain;

using System.Collections.Generic;
using EternalJourney.Cores.Models.Status;
using Godot;

/// <summary>
/// 状態異常を与える命中
/// </summary>
/// <param name="Slot">武器枠（0〜3）</param>
/// <param name="Element">属性</param>
/// <param name="BaseGain">1発あたりの蓄積量</param>
/// <param name="StatusPower">状態異常威力</param>
/// <param name="BaseDamage">弾の基礎威力（破甲の補正に使う）</param>
public readonly record struct StatusHit(int Slot, StatusElement Element, float BaseGain, float StatusPower, float BaseDamage);

/// <summary>
/// 起爆
/// </summary>
/// <param name="Reaction">起爆型の反応</param>
/// <param name="Enhanced">強化版か</param>
/// <param name="StatusPower">後から Lv3 になった武器枠の状態異常威力</param>
public readonly record struct StatusDetonation(StatusReaction Reaction, bool Enhanced, float StatusPower);

/// <summary>
/// 射撃1回の自損
/// </summary>
/// <param name="Amount">ダメージ</param>
/// <param name="IgnoresDefence">防御を無視するか（延焼）</param>
/// <param name="Boost">Amount のうち、掛け合わせで増えた倍率（増えていなければ 1）</param>
public readonly record struct StatusBurn(float Amount, bool IgnoresDefence, float Boost = 1f);

/// <summary>
/// 状態異常・反応によるダメージ
/// </summary>
/// <param name="Amount">防御を計算する前のダメージ</param>
/// <param name="Element">腐食・燃焼によるダメージなら、その属性</param>
/// <param name="Reaction">反応によるダメージなら、その反応</param>
/// <param name="IgnoresDefence">防御を無視するか</param>
/// <param name="HpRate">敵の最大 HP に対する割合で決まるダメージなら、その割合（攻撃力も防御も影響しない。Amount は使わない）</param>
/// <param name="Boost">Amount のうち、掛け合わせで増えた倍率（増えていなければ 1。影響の大きさを数えるため）</param>
public readonly record struct StatusDamage(
    float Amount, StatusElement? Element = null, StatusReaction? Reaction = null, bool IgnoresDefence = false, float HpRate = 0f, float Boost = 1f);

/// <summary>
/// 弾がうつす状態異常
/// </summary>
public readonly record struct StatusPayload(StatusElement Element, float StatusPower);

/// <summary>
/// 敵の1回の射撃（掌握の影響を受けた狙い）
/// </summary>
/// <param name="CanShoot">射撃できるか</param>
/// <param name="Aim">狙うほかの敵（null ならプレイヤーを狙う）</param>
/// <param name="AimErrorDegrees">照準のずれ（度）</param>
/// <param name="Payload">ほかの敵に当たったときにうつす状態異常（発射した時点の状態で決まる）</param>
public sealed record StatusShot(bool CanShoot, IStatusTarget? Aim, float AimErrorDegrees, IReadOnlyList<StatusPayload> Payload);

/// <summary>
/// 状態異常を受ける敵
/// </summary>
public interface IStatusTarget
{
    /// <summary>
    /// 位置
    /// </summary>
    Vector2 GlobalPosition { get; }

    /// <summary>
    /// 射撃する敵か（しない敵の燃焼は、移動の時間で自損する）
    /// </summary>
    bool Shoots { get; }

    /// <summary>
    /// HP が尽きているか
    /// </summary>
    bool IsDefeated { get; }

    /// <summary>
    /// 状態異常・反応によるダメージを受ける
    /// </summary>
    void TakeStatusDamage(StatusDamage damage);
}
