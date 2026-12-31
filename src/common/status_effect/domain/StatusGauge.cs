namespace EternalJourney.Common.StatusEffect.Domain;

using System;
using System.Collections.Generic;
using EternalJourney.Cores.Models.Status;

/// <summary>
/// 状態異常の蓄積量（敵ごと・武器枠ごとに独立。伝染分は属性ごと）
/// </summary>
public sealed class StatusGauge
{
    private readonly StatusGaugeConfig _config;

    /// <summary>
    /// 命中した時刻（感電の補正に使う）
    /// </summary>
    private readonly Queue<double> _hitTimes = new();

    public StatusGauge(StatusGaugeConfig config, StatusElement? element = null)
    {
        _config = config;
        Element = element;
    }

    /// <summary>
    /// 属性（一度も命中していない武器枠は null）
    /// </summary>
    public StatusElement? Element { get; private set; }

    /// <summary>
    /// 蓄積量
    /// </summary>
    public float Value { get; private set; }

    /// <summary>
    /// Lv3 中か
    /// </summary>
    public bool IsLv3 { get; private set; }

    /// <summary>
    /// Lv3 の残り秒数（混乱中の掌握では使わない）
    /// </summary>
    public float Lv3Remaining { get; private set; }

    /// <summary>
    /// この敵で Lv3 になった回数
    /// </summary>
    public int Lv3Count { get; private set; }

    /// <summary>
    /// 最後に蓄積してからの秒数
    /// </summary>
    public float SinceHit { get; private set; }

    /// <summary>
    /// 蓄積量が半分になる残り秒数
    /// </summary>
    public float HalfGainTimer { get; private set; }

    /// <summary>
    /// 状態異常威力
    /// </summary>
    public float StatusPower { get; private set; }

    /// <summary>
    /// 段階（0〜3）
    /// </summary>
    public int Level => IsLv3 ? 3 : Value >= _config.Lv2Threshold ? 2 : Value > 0f ? 1 : 0;

    /// <summary>
    /// 命中を数え、直近の命中数（今回を含む）を返す
    /// </summary>
    public int CountHit(StatusElement element, float statusPower, double now)
    {
        Element = element;
        StatusPower = statusPower;
        _hitTimes.Enqueue(now);
        while (now - _hitTimes.Peek() >= _config.ShockHitWindow)
        {
            _hitTimes.Dequeue();
        }
        return _hitTimes.Count;
    }

    /// <summary>
    /// 蓄積する（Lv3 中は増えない）。1発だけでも Lv1 の効果が出るよう、最低の値を保証する
    /// </summary>
    /// <param name="gain">耐性補正を掛ける前の蓄積量</param>
    /// <param name="max">上限（null なら上限なし）</param>
    public void Add(float gain, float? max)
    {
        if (IsLv3)
        {
            return;
        }
        float resisted = HalfGainTimer > 0f ? gain * HALF_GAIN : gain;
        Value = Math.Max(Value + resisted, _config.MinValueOnHit);
        if (max is float limit)
        {
            Value = Math.Min(Value, limit);
        }
        SinceHit = 0f;
    }

    /// <summary>
    /// 伝染したゲージを受け取る（今の値より小さければ値は変わらない）
    /// </summary>
    public void Infect(float value, float statusPower)
    {
        // 切れた伝染分の威力は引き継がない
        StatusPower = Value > 0f ? Math.Max(StatusPower, statusPower) : statusPower;
        Value = Math.Max(Value, value);
        SinceHit = 0f;
    }

    /// <summary>
    /// 時間を進め、減らす
    /// </summary>
    /// <param name="frozen">ゲージが減らない間か（浸透）</param>
    public void Tick(float delta, bool frozen)
    {
        SinceHit += delta;
        HalfGainTimer = Math.Max(0f, HalfGainTimer - delta);
        if (IsLv3)
        {
            Lv3Remaining -= delta;
            return;
        }
        if (frozen || Value <= 0f || Element is not StatusElement element)
        {
            return;
        }
        StatusDecayConfig decay = _config.Decay[element];
        float elapsed = Math.Min(delta, SinceHit - decay.Delay);
        if (elapsed <= 0f)
        {
            return;
        }
        float floor = SinceHit <= _config.MinLv1Duration ? Math.Min(Value, _config.MinValueOnHit) : 0f;
        Value = Math.Max(Value - decay.PerSecond * elapsed, floor);
    }

    /// <summary>
    /// Lv3 に必要な量
    /// </summary>
    public float Lv3Required(StatusProfile profile)
    {
        float required = _config.Lv3Threshold * MathF.Pow(_config.Lv3GrowthRate, Lv3Count);
        return profile.Lv3ThresholdMax is float max ? Math.Min(required, max) : required;
    }

    /// <summary>
    /// 必要量に達しているか
    /// </summary>
    public bool ReachesLv3(StatusProfile profile) => !IsLv3 && Value > 0f && Value >= Lv3Required(profile);

    /// <summary>
    /// Lv3 にする
    /// </summary>
    public void EnterLv3(float duration)
    {
        IsLv3 = true;
        Lv3Count++;
        Lv3Remaining = duration;
    }

    /// <summary>
    /// 溜まり方によらず Lv3 にする（SP スキル）。Lv3 中なら、残り時間と威力の大きいほうを残す
    /// </summary>
    public void ForceLv3(float duration, float statusPower)
    {
        StatusPower = Level > 0 ? Math.Max(StatusPower, statusPower) : statusPower;
        Lv3Remaining = IsLv3 ? Math.Max(Lv3Remaining, duration) : duration;
        IsLv3 = true;
        SinceHit = 0f;
    }

    /// <summary>
    /// Lv1 に戻す
    /// </summary>
    /// <param name="halfGainDuration">この後、蓄積量が半分になる秒数</param>
    public void ReturnToLv1(float halfGainDuration)
    {
        IsLv3 = false;
        Lv3Remaining = 0f;
        Value = _config.ResetValue;
        HalfGainTimer = halfGainDuration;
    }

    /// <summary>
    /// 耐性補正（Lv1 に戻した直後のボス）
    /// </summary>
    private const float HALF_GAIN = 0.5f;
}
