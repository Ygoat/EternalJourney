namespace EternalJourney.Cores.Pooling;

using System;

/// <summary>
/// プールに作り置きしすぎたものを見分ける。最近の「同時に使った最大数」を覚え、それを超えて持っている分を余りとみなす。
/// 数の上限ではないので、足りなければいつでも作り足せる
/// </summary>
public sealed class PoolTrimmer
{
    /// <summary>
    /// 何回取り出すごとに、最大数を数え直すか
    /// </summary>
    public const int WINDOW = 64;

    private int _count;

    private int _peak;

    private int _previousPeak;

    /// <summary>
    /// 1つ取り出した
    /// </summary>
    /// <param name="active">今使っている数（取り出したものを含む）</param>
    public void Acquired(int active)
    {
        _peak = Math.Max(_peak, active);
        if (++_count >= WINDOW)
        {
            _previousPeak = _peak;
            _peak = active;
            _count = 0;
        }
    }

    /// <summary>
    /// 余っているか（戻ってきたものを、プールに残さず解放してよいか）
    /// </summary>
    /// <param name="owned">今持っている数（使用中と待機中の合計）</param>
    public bool IsSurplus(int owned) => owned > Math.Max(_peak, _previousPeak);
}
