namespace EternalJourney.Enemy.Column;

using Godot;

/// <summary>
/// 隊列型の敵の位置計算（隊で周回し、横一列に並ぶ）
/// </summary>
public static class ColumnMath
{
    /// <summary>
    /// 中心から角度・半径の位置
    /// </summary>
    public static Vector2 OrbitPosition(Vector2 center, float radius, float angle) =>
        center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

    /// <summary>
    /// 中心から見た角度
    /// </summary>
    public static float AngleOf(Vector2 center, Vector2 position) => (position - center).Angle();

    /// <summary>
    /// 周回の進む向き（角度が増える向き）の接線
    /// </summary>
    public static Vector2 Tangent(float angle, float direction) =>
        new Vector2(-Mathf.Sin(angle), Mathf.Cos(angle)) * direction;

    /// <summary>
    /// 隊の中央の角度。先頭から番号ぶん遅れて同じ円を回っているので、自分の角度から求められる
    /// </summary>
    /// <param name="ownAngle">自分の角度</param>
    /// <param name="index">隊の中の番号（0 が先頭）</param>
    /// <param name="count">隊の人数</param>
    /// <param name="gapAngle">前の機体との角度の差</param>
    /// <param name="direction">回る向き（1 / -1）</param>
    public static float LineCenterAngle(float ownAngle, int index, int count, float gapAngle, float direction) =>
        ownAngle + direction * (index - (count - 1) / 2f) * gapAngle;

    /// <summary>
    /// 横一列（船の方を向いた隊列）での自分の位置。先頭ほど進む向きの側に並ぶ
    /// </summary>
    public static Vector2 LineSlot(Vector2 center, float radius, float centerAngle, int index, int count, float spacing, float direction) =>
        OrbitPosition(center, radius, centerAngle) + Tangent(centerAngle, direction) * ((count - 1) / 2f - index) * spacing;

    /// <summary>
    /// 目標へ向かう1フレームの移動量（行き過ぎない）
    /// </summary>
    public static Vector2 StepToward(Vector2 from, Vector2 to, float speed, float delta) =>
        (to - from).LimitLength(speed * delta);
}
