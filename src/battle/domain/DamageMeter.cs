namespace EternalJourney.Battle.Domain;

using System;
using System.Linq;

/// <summary>
/// 1分間に与えたダメージに応じたボーナス
/// </summary>
/// <param name="Damage">その1分間に与えたダメージ</param>
/// <param name="Score">加算するスコア</param>
public readonly record struct DamageBonus(float Damage, int Score);

/// <summary>
/// 与えたダメージを1分間積み上げる。1分が過ぎるたびにボーナスを出し、0 から積み上げ直す。
/// 今の勢いとして、直近の数秒間の DPS（1秒あたりのダメージ）も測る
/// </summary>
public class DamageMeter
{
    /// <summary>
    /// 積み上げる長さ（秒）
    /// </summary>
    public const int INTERVAL = 60;

    /// <summary>
    /// ダメージ 1 あたりのボーナススコア
    /// </summary>
    public const float SCORE_PER_DAMAGE = 0.2f;

    /// <summary>
    /// DPS を測る長さ（秒）。短いと1発ごとに数字が跳ね、長いと変化が遅れる
    /// </summary>
    public const float DPS_WINDOW = 3f;

    /// <summary>
    /// DPS を測る長さの刻みの数
    /// </summary>
    private const int SLICES = 12;

    private const float SLICE_TIME = DPS_WINDOW / SLICES;

    /// <summary>
    /// 刻みごとのダメージ（古いものから上書きする）
    /// </summary>
    private readonly float[] _slices = new float[SLICES];

    /// <summary>
    /// 刻みの途中のダメージ
    /// </summary>
    private float _slice;

    private float _sliceTime;

    private int _next;

    /// <summary>
    /// 戦った時間（秒）
    /// </summary>
    private double _elapsed;

    private int _minutes;

    private double _total;

    /// <summary>
    /// 今の1分間に積み上げたダメージ
    /// </summary>
    public float Total => (float)_total;

    /// <summary>
    /// 今の DPS（直近の数秒間の平均。刻みごとに変わり、1分が過ぎても 0 には戻さない）
    /// </summary>
    public float Dps { get; private set; }

    /// <summary>
    /// 終わった1分間のうち、いちばん多かったダメージ
    /// </summary>
    private float _best;

    /// <summary>
    /// 1分間に与えた最大のダメージ（途中の1分間も数える）
    /// </summary>
    public float MaxTotal => Math.Max(_best, Total);

    /// <summary>
    /// 最大の DPS
    /// </summary>
    public float MaxDps { get; private set; }

    /// <summary>
    /// 与えたダメージを積み上げる
    /// </summary>
    public void Add(float damage)
    {
        _total += damage;
        _slice += damage;
    }

    /// <summary>
    /// 戦闘の時間を進める
    /// </summary>
    /// <returns>1分が過ぎたときだけ、その1分間のボーナス</returns>
    public DamageBonus? Advance(float delta)
    {
        AdvanceDps(delta);
        _elapsed += delta;
        int minutes = (int)(_elapsed / INTERVAL);
        if (minutes == _minutes)
        {
            return null;
        }
        _minutes = minutes;
        float damage = Total;
        _best = MaxTotal;
        _total = 0;
        return new DamageBonus(damage, BonusOf(damage));
    }

    private void AdvanceDps(float delta)
    {
        _sliceTime += delta;
        if (_sliceTime < SLICE_TIME)
        {
            return;
        }
        _sliceTime %= SLICE_TIME;
        _slices[_next] = _slice;
        _next = (_next + 1) % SLICES;
        _slice = 0f;
        Dps = _slices.Sum() / DPS_WINDOW;
        MaxDps = Math.Max(MaxDps, Dps);
    }

    /// <summary>
    /// ダメージに応じたボーナススコア
    /// </summary>
    public static int BonusOf(float damage) => (int)MathF.Round(Math.Max(0f, damage) * SCORE_PER_DAMAGE);
}
