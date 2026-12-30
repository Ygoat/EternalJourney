namespace EternalJourney.BattleEnding.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.Battle.Domain;

/// <summary>
/// バトルの終わりの演出ロジックインターフェース
/// </summary>
public interface IBattleEndingLogic : ILogicBlock;

/// <summary>
/// バトルの終わりの進行（船の撃墜 → 沈んでいく間に画面が暗くなる → ゲームオーバー）
/// </summary>
[Meta]
public partial class BattleEndingLogic : LogicBlock, IBattleEndingLogic
{
    public BattleEndingLogic()
    {
        // ステートを事前確保
        Set(new BattleEndingState.Watching());
        Set(new BattleEndingState.Sinking());
        Set(new BattleEndingState.Finished());
    }

    /// <summary>
    /// 撃墜されてからゲームオーバーになるまでの時間（秒。船が画面の下へ落ちきる長さ）
    /// </summary>
    public const float SINK_DURATION = 3.3f;

    /// <summary>
    /// 画面が暗くなり始める時刻（秒）
    /// </summary>
    public const float DARKEN_START = 2.2f;

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 船が撃墜された
        /// </summary>
        public readonly record struct ShipSunk;

        /// <summary>
        /// 時間が進んだ
        /// </summary>
        public readonly record struct Process(float Delta);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 画面の暗さ（0 = そのまま、1 = 真っ暗）
        /// </summary>
        public readonly record struct DarknessChanged(float Darkness);
    }
}

/// <summary>
/// バトルの終わりの演出の状態定義
/// </summary>
[StateDiagram]
public abstract partial record BattleEndingState : LogicBlockState
{
    /// <summary>
    /// 船が撃墜されるのを見張っている
    /// </summary>
    public record Watching : BattleEndingState, IGet<BattleEndingLogic.Input.ShipSunk>
    {
        private AutoValue<bool>.Binding? _sunkBinding;

        public Watching()
        {
            this.OnEnter(() =>
            {
                _sunkBinding = Get<IBattleRepo>().ShipSunk.Bind();
                _sunkBinding.OnValue(OnSunkChanged);
            });
            this.OnExit(() =>
            {
                _sunkBinding?.Dispose();
                _sunkBinding = null;
            });
        }

        private void OnSunkChanged(bool sunk)
        {
            if (sunk)
            {
                Input(new BattleEndingLogic.Input.ShipSunk());
            }
        }

        public Type On(in BattleEndingLogic.Input.ShipSunk input) => To<Sinking>();
    }

    /// <summary>
    /// 船が沈んでいる
    /// </summary>
    public record Sinking : BattleEndingState, IGet<BattleEndingLogic.Input.Process>
    {
        private float _elapsed;

        public Sinking()
        {
            this.OnEnter(() => _elapsed = 0f);
        }

        public Type On(in BattleEndingLogic.Input.Process input)
        {
            _elapsed += input.Delta;
            const float length = BattleEndingLogic.SINK_DURATION - BattleEndingLogic.DARKEN_START;
            Output(new BattleEndingLogic.Output.DarknessChanged(
                Math.Clamp((_elapsed - BattleEndingLogic.DARKEN_START) / length, 0f, 1f)));
            return _elapsed >= BattleEndingLogic.SINK_DURATION ? To<Finished>() : ToSelf();
        }
    }

    /// <summary>
    /// 沈みきった
    /// </summary>
    public record Finished : BattleEndingState
    {
        public Finished()
        {
            this.OnEnter(() => Get<IBattleRepo>().NotifyGameOver());
        }
    }
}
