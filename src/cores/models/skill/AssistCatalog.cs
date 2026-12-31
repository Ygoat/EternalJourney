namespace EternalJourney.Cores.Models.Skill;

using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// 船のまわりに出る援護1つ分の働き（威力と数は仮の値）
/// </summary>
/// <param name="Type">スキルの種類</param>
/// <param name="Interval">攻撃の間隔（秒。0 なら時間では起きず、動きに合わせて当たる）</param>
/// <param name="Damage">1発・1回の威力</param>
/// <param name="Count">一度に出る数</param>
/// <param name="Radius">届く範囲・爆発の半径（px）</param>
/// <param name="OnStruck">船が攻撃を受けたときに起きるか（Interval は続けて起きない間隔になる）</param>
public sealed record AssistSpec(
    SkillType Type, float Interval, float Damage = 0f, int Count = 1, float Radius = 0f, bool OnStruck = false);

/// <summary>
/// 援護のマスタ（どのスキルで出るか・長さは SkillCatalog にある）
/// </summary>
public static class AssistCatalog
{
    /// <summary>斉射: 敵を追う弾をまとめて放つ</summary>
    public static readonly AssistSpec Salvo = new(SkillType.Salvo, 0.5f, Damage: 4.5f, Count: 4, Radius: 620f);

    /// <summary>爆撃: 敵が最も集まっている場所へ爆弾を落とす</summary>
    public static readonly AssistSpec Bombard = new(SkillType.Bombard, 1f, Damage: 40f, Radius: 110f);

    /// <summary>旋光: 船のまわりを回る光線（Damage は1周で1回当たる分）</summary>
    public static readonly AssistSpec Sweep = new(SkillType.Sweep, 0f, Damage: 14f, Radius: 340f);

    /// <summary>僚機: 砲台と同じ武器で撃ち、最後に突撃して爆発する（Damage と Radius は突撃の爆発）</summary>
    public static readonly AssistSpec Wingmen = new(SkillType.Wingmen, 0f, Damage: 45f, Count: 4, Radius: 90f);

    /// <summary>防衛機: 船のまわりの2門の小型砲</summary>
    public static readonly AssistSpec Sentry = new(SkillType.Sentry, 0.25f, Damage: 2.5f, Count: 2, Radius: 360f);

    /// <summary>報復: 攻撃を受けるたびの衝撃波</summary>
    public static readonly AssistSpec Retaliate = new(SkillType.Retaliate, 0.4f, Damage: 14f, Radius: 280f, OnStruck: true);

    /// <summary>鈍化: 船のまわりの、敵を遅くする場（働きは BattleBuff.Slow）</summary>
    public static readonly AssistSpec Slowdown = new(SkillType.Slowdown, 0f);

    /// <summary>
    /// 僚機の武器の、元の砲台に対する威力の割合
    /// </summary>
    public const float WINGMAN_WEAPON_RATE = 0.6f;

    /// <summary>
    /// 僚機が突撃する時間（秒。効果の終わりのこの間は撃たない）
    /// </summary>
    public const float WINGMAN_CHARGE_TIME = 1f;

    /// <summary>
    /// 旋光が1周する時間（秒）
    /// </summary>
    public const float SWEEP_PERIOD = 1.5f;

    /// <summary>
    /// 護衛機（研究）のレーザーがダメージを与える間隔（秒）と、届く範囲（px）
    /// </summary>
    public const float ESCORT_INTERVAL = 0.4f;

    public const float ESCORT_RANGE = 380f;

    /// <summary>
    /// 刃輪（研究）の回転刃の数（1つの回転刃は4枚刃）
    /// </summary>
    public const int BLADE_ROTORS = 6;

    /// <summary>
    /// 刃輪が削る間隔（秒）・回転刃が船を回る軌道の半径（px）・刃の長さ（px）
    /// </summary>
    public const float BLADE_INTERVAL = 0.25f;

    public const float BLADE_ORBIT = 250f;

    public const float BLADE_LENGTH = 70f;

    /// <summary>
    /// 刃の先から、敵の機体に当たったとみなす幅（px）
    /// </summary>
    private const float BLADE_MARGIN = 8f;

    /// <summary>
    /// 船の中心から、刃輪が届く一番遠い所まで（px）
    /// </summary>
    public const float BLADE_REACH = BLADE_ORBIT + BLADE_LENGTH + BLADE_MARGIN;

    /// <summary>
    /// 船の中心から見た回転刃の位置
    /// </summary>
    /// <param name="index">何番目の回転刃か</param>
    /// <param name="orbit">船を回った角度（ラジアン）</param>
    public static Vector2 RotorAt(int index, float orbit) =>
        Vector2.FromAngle(orbit + (index * MathF.Tau / BLADE_ROTORS)) * BLADE_ORBIT;

    /// <summary>
    /// どれかの回転刃が届いているか
    /// </summary>
    /// <param name="offset">船の中心から見た敵の位置</param>
    /// <param name="orbit">船を回った角度（ラジアン）</param>
    public static bool TouchesRotor(Vector2 offset, float orbit)
    {
        // 回転刃は等間隔に並ぶので、一番近い1つだけを見ればよい
        int nearest = (int)MathF.Round((offset.Angle() - orbit) / (MathF.Tau / BLADE_ROTORS));
        return offset.DistanceTo(RotorAt(nearest, orbit)) <= BLADE_LENGTH + BLADE_MARGIN;
    }

    /// <summary>
    /// 光線がこのフレームで敵を通り過ぎたか（回る向きに、前の角度の後から今の角度までに敵がいるか）
    /// </summary>
    /// <param name="previous">前の角度（ラジアン）</param>
    /// <param name="current">今の角度（ラジアン。previous 以上）</param>
    /// <param name="target">敵の角度（ラジアン）</param>
    public static bool Passed(float previous, float current, float target)
    {
        float ahead = (target - previous) % MathF.Tau;
        ahead = ahead < 0f ? ahead + MathF.Tau : ahead;
        return ahead > 0f && ahead <= current - previous;
    }

    /// <summary>
    /// まわりに仲間がいちばん多い場所の番号（同じなら先のもの。空なら -1）
    /// </summary>
    /// <param name="positions">敵の位置（x, y）</param>
    /// <param name="radius">まわりとみなす半径</param>
    public static int DensestIndex(IReadOnlyList<(float X, float Y)> positions, float radius)
    {
        int best = -1;
        int bestCount = 0;
        for (int i = 0; i < positions.Count; i++)
        {
            (float x, float y) = positions[i];
            int count = positions.Count(p => ((p.X - x) * (p.X - x)) + ((p.Y - y) * (p.Y - y)) <= radius * radius);
            if (count > bestCount)
            {
                best = i;
                bestCount = count;
            }
        }
        return best;
    }
}
