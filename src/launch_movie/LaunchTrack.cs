namespace EternalJourney.LaunchMovie;

using Godot;

/// <summary>
/// 時刻ごとの値をなめらかにつなぐ動き（カメラ・船の位置や向き）。行き過ぎない曲線でつなぐ
/// </summary>
public sealed class LaunchTrack
{
    private readonly (float Time, Vector3 Value)[] _keys;

    /// <param name="keys">時刻の順に並べた値</param>
    public LaunchTrack(params (float Time, Vector3 Value)[] keys) => _keys = keys;

    /// <summary>
    /// 動かない値
    /// </summary>
    public static LaunchTrack Fixed(float x, float y, float z) => new((0f, new Vector3(x, y, z)));

    /// <summary>
    /// その時刻の値（両端の外では端の値）
    /// </summary>
    public Vector3 At(float time)
    {
        if (time <= _keys[0].Time)
        {
            return _keys[0].Value;
        }
        for (int i = 0; i < _keys.Length - 1; i++)
        {
            if (time < _keys[i + 1].Time)
            {
                float span = _keys[i + 1].Time - _keys[i].Time;
                float t = (time - _keys[i].Time) / span;
                float t2 = t * t;
                float t3 = t2 * t;
                return _keys[i].Value * (2f * t3 - 3f * t2 + 1f) + Slope(i) * span * (t3 - 2f * t2 + t)
                    + _keys[i + 1].Value * (3f * t2 - 2f * t3) + Slope(i + 1) * span * (t3 - t2);
            }
        }
        return _keys[^1].Value;
    }

    /// <summary>
    /// i 番目の点を通る速さ。向きが変わる点と端では、行き過ぎないように調整する
    /// </summary>
    private Vector3 Slope(int i)
    {
        if (i == 0)
        {
            return Vector3.Zero;
        }
        Vector3 before = Rate(i - 1);
        if (i == _keys.Length - 1)
        {
            return before;
        }
        Vector3 after = Rate(i);
        return new Vector3(Blend(before.X, after.X), Blend(before.Y, after.Y), Blend(before.Z, after.Z));
    }

    private Vector3 Rate(int i) => (_keys[i + 1].Value - _keys[i].Value) / (_keys[i + 1].Time - _keys[i].Time);

    private static float Blend(float a, float b) => a * b <= 0f ? 0f : 2f * a * b / (a + b);
}
