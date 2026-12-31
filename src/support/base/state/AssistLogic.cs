namespace EternalJourney.Support.Base.State;

using System;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Game.Domain;

/// <summary>
/// 援護ロジックインターフェース
/// </summary>
public interface IAssistLogic : ILogicBlock;

/// <summary>
/// 援護ロジック（どの援護も同じ仕組みで動く）。スキルが発動すると始まり、時間が過ぎるか船が沈むと終わる。
/// 始まっている間は、決まった間隔か、船が攻撃を受けるたびに攻撃を起こす
/// </summary>
[Meta]
public partial class AssistLogic : LogicBlock, IAssistLogic
{
    public AssistLogic()
    {
        // ステートを事前確保
        Set(new AssistState.Idle());
        Set(new AssistState.Running());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// バトルが始まった（Repo から通知）
        /// </summary>
        public readonly record struct BattleStarted;

        /// <summary>
        /// 援護を始める（Repo から通知。ほかの種類の援護も届く）
        /// </summary>
        public readonly record struct Begin(SkillType Type, float Duration);

        /// <summary>
        /// フレーム処理
        /// </summary>
        public readonly record struct Process(float Delta);

        /// <summary>
        /// 船が沈んだ
        /// </summary>
        public readonly record struct ShipSunk;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// この試合で使う援護なので、出せるように用意する（バトルの始まり）
        /// </summary>
        public readonly record struct Prepared;

        /// <summary>
        /// 援護が始まった
        /// </summary>
        public readonly record struct Begun(float Duration);

        /// <summary>
        /// 攻撃を起こす
        /// </summary>
        public readonly record struct Attacked;

        /// <summary>
        /// 時間が進んだ
        /// </summary>
        /// <param name="Elapsed">始まってからの秒数</param>
        /// <param name="Remaining">残りの秒数</param>
        /// <param name="Delta">前のフレームからの秒数</param>
        public readonly record struct Advanced(float Elapsed, float Remaining, float Delta);

        /// <summary>
        /// 援護が終わった
        /// </summary>
        public readonly record struct Ended;

        /// <summary>
        /// フレーム処理の要否
        /// </summary>
        public readonly record struct ProcessingChanged(bool Enabled);
    }
}

/// <summary>
/// 援護の状態定義
/// </summary>
[StateDiagram]
public abstract partial record AssistState : LogicBlockState, IGet<AssistLogic.Input.BattleStarted>, IGet<AssistLogic.Input.Begin>
{
    public AssistState()
    {
        this.OnEnter(() =>
        {
            Get<IBattleRepo>().AssistStarted += OnAssistStarted;
            Get<IBattleRepo>().BattleStarted += OnBattleStarted;
        });
        this.OnExit(() =>
        {
            Get<IBattleRepo>().BattleStarted -= OnBattleStarted;
            Get<IBattleRepo>().AssistStarted -= OnAssistStarted;
        });
    }

    // 購読したステートがもう今のステートではないことがあるので、判断は入力を受けたステートで行う
    private void OnBattleStarted() => Input(new AssistLogic.Input.BattleStarted());

    private void OnAssistStarted(SkillType type, float duration) => Input(new AssistLogic.Input.Begin(type, duration));

    public Type On(in AssistLogic.Input.BattleStarted input)
    {
        if (Get<IGameRepo>().SelectedSkills.Contains(Get<AssistSpec>().Type))
        {
            Output(new AssistLogic.Output.Prepared());
        }
        return ToSelf();
    }

    /// <summary>
    /// 始める（続いている間にもう一度来たら、いったん終わらせて始め直す）
    /// </summary>
    public Type On(in AssistLogic.Input.Begin input)
    {
        if (input.Type != Get<AssistSpec>().Type)
        {
            return ToSelf();
        }
        if (this is Running current)
        {
            Output(new AssistLogic.Output.Ended());
            current.Duration = input.Duration;
            current.Restart();
            return ToSelf();
        }
        Get<Running>().Duration = input.Duration;
        return To<Running>();
    }

    /// <summary>
    /// 待機
    /// </summary>
    public record Idle : AssistState
    {
        public Idle()
        {
            this.OnEnter(() => Output(new AssistLogic.Output.ProcessingChanged(false)));
        }
    }

    /// <summary>
    /// 援護中
    /// </summary>
    public record Running : AssistState, IGet<AssistLogic.Input.Process>, IGet<AssistLogic.Input.ShipSunk>
    {
        /// <summary>
        /// 長さ（秒。遷移する前に設定する）
        /// </summary>
        public float Duration { get; set; }

        // 可変の値は Restart で初期化する
        private float _elapsed;
        private float _nextAttack;

        private AutoValue<bool>.Binding? _sunkBinding;

        public Running()
        {
            this.OnEnter(() =>
            {
                Get<IBattleRepo>().ShipStruck += OnShipStruck;
                Restart();
                Output(new AssistLogic.Output.ProcessingChanged(true));
                _sunkBinding = Get<IBattleRepo>().ShipSunk.Bind();
                _sunkBinding.OnValue(OnSunkChanged);
            });
            this.OnExit(() =>
            {
                Output(new AssistLogic.Output.Ended());
                _sunkBinding?.Dispose();
                _sunkBinding = null;
                Get<IBattleRepo>().ShipStruck -= OnShipStruck;
            });
        }

        /// <summary>
        /// 最初から数え直す
        /// </summary>
        public void Restart()
        {
            _elapsed = 0f;
            _nextAttack = 0f;
            Output(new AssistLogic.Output.Begun(Duration));
        }

        private void OnSunkChanged(bool sunk)
        {
            if (sunk)
            {
                Input(new AssistLogic.Input.ShipSunk());
            }
        }

        public Type On(in AssistLogic.Input.ShipSunk input) => To<Idle>();

        private void OnShipStruck()
        {
            AssistSpec spec = Get<AssistSpec>();
            if (spec.OnStruck && _elapsed >= _nextAttack)
            {
                _nextAttack = _elapsed + spec.Interval;
                Output(new AssistLogic.Output.Attacked());
            }
        }

        public Type On(in AssistLogic.Input.Process input)
        {
            AssistSpec spec = Get<AssistSpec>();
            // 同じ間隔の攻撃の回数が、フレームの刻みで変わらないように、時間の前に起こす
            while (!spec.OnStruck && spec.Interval > 0f && _elapsed >= _nextAttack && _nextAttack < Duration - 0.01f)
            {
                _nextAttack += spec.Interval;
                Output(new AssistLogic.Output.Attacked());
            }
            _elapsed += input.Delta;
            if (_elapsed >= Duration)
            {
                return To<Idle>();
            }
            Output(new AssistLogic.Output.Advanced(_elapsed, Duration - _elapsed, input.Delta));
            return ToSelf();
        }
    }
}
