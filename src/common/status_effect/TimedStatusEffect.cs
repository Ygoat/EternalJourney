namespace EternalJourney.Common.StatusEffect;

using System;
using Chickensoft.LogicBlocks;
using EternalJourney.Common.StatusEffect.State;
using Godot;

/// <summary>
/// 時間で切れる状態異常の基底（ハッキング・感電など）。掛かった／切れたをイベントで知らせる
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
    /// 次に掛けるときの効果時間（秒）
    /// </summary>
    public float Duration { get; set; }

    /// <summary>
    /// 掛かっているか
    /// </summary>
    public bool IsActive { get; private set; }

    private readonly TimedEffectLogic _logic = new();

    private readonly LogicBlock.Binding _binding;

    protected TimedStatusEffect(float defaultDuration)
    {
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

    public override void Apply() => _logic.Input(new TimedEffectLogic.Input.Apply(Duration));

    public override void Remove() => _logic.Input(new TimedEffectLogic.Input.Remove());
}
