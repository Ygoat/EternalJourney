namespace EternalJourney.Common.StatusEffect;

using System;
using Chickensoft.LogicBlocks;
using EternalJourney.Common.StatusEffect.State;
using Godot;

/// <summary>
/// 時間で切れる状態異常の基底。掛かった／切れた／一定の間隔が過ぎたをイベントで知らせる。
/// 時間は _Process で数えるので、シーンツリーに入る前の敵にも掛けられ、入った時点から減り始める
/// </summary>
public abstract partial class TimedStatusEffect : StatusEffect
{
    /// <summary>
    /// 掛かったときのイベント
    /// </summary>
    public event Action? Started;

    /// <summary>
    /// 切れたときのイベント
    /// </summary>
    public event Action? Ended;

    /// <summary>
    /// 掛かっている間、一定の間隔ごとに起きるイベント（毒のダメージなど）
    /// </summary>
    public event Action? Ticked;

    /// <summary>
    /// 次に掛けるときの効果時間（秒）
    /// </summary>
    public float Duration { get; set; }

    /// <summary>
    /// 効果時間の倍率（研究・スキルによる延長。受ける敵が設定する）
    /// </summary>
    public Func<float> DurationScale { get; set; } = () => 1f;

    /// <summary>
    /// 掛かっているか
    /// </summary>
    public bool IsActive { get; private set; }

    private readonly TimedEffectLogic _logic = new();

    private readonly LogicBlock.Binding _binding;

    private readonly float _tickInterval;

    /// <param name="defaultDuration">既定の効果時間（秒）</param>
    /// <param name="tickInterval">Ticked を起こす間隔（秒。0 なら起こさない）</param>
    protected TimedStatusEffect(float defaultDuration, float tickInterval = 0f)
    {
        _tickInterval = tickInterval;
        Duration = defaultDuration;
        RemoveTime = defaultDuration;
        _binding = _logic.Bind();
        _binding
            .OnOutput((in TimedEffectLogic.Output.Started _) =>
            {
                IsActive = true;
                SetProcess(true);
                Started?.Invoke();
            })
            .OnOutput((in TimedEffectLogic.Output.Ticked _) => Ticked?.Invoke())
            .OnOutput((in TimedEffectLogic.Output.Ended _) =>
            {
                IsActive = false;
                SetProcess(false);
                Ended?.Invoke();
            });
        _logic.Start<TimedEffectState.Inactive>();
    }

    public override void _Ready() => SetProcess(IsActive);

    // 一時停止中（研究など）は時間を進めない
    public override void _Process(double delta) => _logic.Input(new TimedEffectLogic.Input.Process((float)delta));

    public override void Apply() => Apply(Duration);

    /// <summary>
    /// 長さを指定して掛ける（0 以下なら既定の長さ）
    /// </summary>
    public void Apply(float duration) => _logic.Input(new TimedEffectLogic.Input.Apply(
        (duration > 0f ? duration : Duration) * DurationScale(), _tickInterval));

    public override void Remove() => _logic.Input(new TimedEffectLogic.Input.Remove());
}
