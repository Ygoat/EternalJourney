namespace EternalJourney.Enemy.Strategies.Movement;

using Godot;

/// <summary>
/// ボスが通る、船のまわりの道（角の丸い輪）。道の上の位置を、船首側の中央から時計回りの距離（px）で表す。
/// どこへ行くときもこの道をたどるので、船体の上は通らない
/// </summary>
public class BossCourse
{
    /// <summary>
    /// 道を区切る数（距離から位置を引くための表の大きさ）
    /// </summary>
    private const int SEGMENTS = 128;

    /// <summary>
    /// 角の張り具合（2 でだ円、大きいほど四角に近い）
    /// </summary>
    private const float SQUARENESS = 4f;

    private readonly Vector2[] _points = new Vector2[SEGMENTS + 1];

    /// <summary>
    /// 始点からの距離
    /// </summary>
    private readonly float[] _lengths = new float[SEGMENTS + 1];

    /// <summary>
    /// 1周の長さ（px）
    /// </summary>
    public float Length => _lengths[SEGMENTS];

    /// <summary>
    /// 船首側の中央
    /// </summary>
    public float Front => 0f;

    /// <summary>
    /// 船尾側の中央
    /// </summary>
    public float Rear { get; }

    /// <summary>
    /// 船の右・左
    /// </summary>
    public float[] Sides { get; }

    /// <summary>
    /// 四隅（右上・右下・左下・左上）
    /// </summary>
    public float[] Corners { get; }

    /// <param name="center">船の中心</param>
    /// <param name="side">左右の広がり（px）</param>
    /// <param name="front">船首側の広がり（px）</param>
    /// <param name="rear">船尾側の広がり（px）</param>
    public BossCourse(Vector2 center, float side, float front, float rear)
    {
        for (int i = 0; i <= SEGMENTS; i++)
        {
            float angle = Mathf.Tau * i / SEGMENTS;
            _points[i] = center + Around(angle, side, front, rear);
            _lengths[i] = i == 0 ? 0f : _lengths[i - 1] + _points[i - 1].DistanceTo(_points[i]);
        }
        Rear = LengthAt(Mathf.Pi);
        Sides = new[] { LengthAt(Mathf.Pi / 2f), LengthAt(Mathf.Pi * 1.5f) };
        float upper = Mathf.Atan2(side, front);
        float lower = Mathf.Pi - Mathf.Atan2(side, rear);
        Corners = new[] { LengthAt(upper), LengthAt(lower), LengthAt(Mathf.Tau - lower), LengthAt(Mathf.Tau - upper) };
    }

    /// <summary>
    /// 道の上の位置
    /// </summary>
    /// <param name="at">船首側の中央からの距離（px。1周を超えてもよい）</param>
    public Vector2 PointAt(float at)
    {
        float rest = Mathf.PosMod(at, Length);
        int low = 0;
        int high = SEGMENTS;
        while (high - low > 1)
        {
            int middle = (low + high) / 2;
            if (_lengths[middle] <= rest)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }
        return _points[low].Lerp(_points[high], (rest - _lengths[low]) / (_lengths[high] - _lengths[low]));
    }

    /// <summary>
    /// 近い方へ回ったときの、向きの付いた距離（時計回りが正）
    /// </summary>
    public float Shortest(float from, float to) => Mathf.PosMod(to - from + (Length / 2f), Length) - (Length / 2f);

    private float LengthAt(float angle)
    {
        float at = angle / Mathf.Tau * SEGMENTS;
        int index = Mathf.Min((int)at, SEGMENTS - 1);
        return Mathf.Lerp(_lengths[index], _lengths[index + 1], at - index);
    }

    private static Vector2 Around(float angle, float side, float front, float rear)
    {
        var dir = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
        float x = Mathf.Abs(dir.X) / side;
        float y = Mathf.Abs(dir.Y) / (dir.Y < 0f ? front : rear);
        return dir * Mathf.Pow(Mathf.Pow(x, SQUARENESS) + Mathf.Pow(y, SQUARENESS), -1f / SQUARENESS);
    }
}
