namespace EternalJourney.Support.Companion.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;

/// <summary>
/// 付き従う味方のロジックインターフェース
/// </summary>
public interface ICompanionLogic : ILogicBlock;

/// <summary>
/// 付き従う味方（護衛機・刃輪）のロジック。研究で威力が付くと現れ、船が沈むまで決まった間隔で攻撃し続ける
/// </summary>
[Meta]
public partial class CompanionLogic : LogicBlock, ICompanionLogic
{
    public CompanionLogic()
    {
        // ステートを事前確保
        Set(new CompanionState.Absent());
        Set(new CompanionState.Following());
    }

    /// <summary>
    /// 設定
    /// </summary>
    /// <param name="AtkOf">研究の強化から、1回の威力を取り出す</param>
    /// <param name="Interval">攻撃の間隔（秒）</param>
    /// <param name="CountOf">研究の強化から、味方の数を取り出す（省くと1つ）</param>
    public sealed record Settings(Func<ResearchBonus, float> AtkOf, float Interval, Func<ResearchBonus, int>? CountOf = null);

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 威力が付いた
        /// </summary>
        public readonly record struct Joined;

        /// <summary>
        /// 船が沈んだ
        /// </summary>
        public readonly record struct ShipSunk;

        /// <summary>
        /// フレーム処理
        /// </summary>
        public readonly record struct Process(float Delta);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 現れた／いなくなった
        /// </summary>
        public readonly record struct PresenceChanged(bool Present);

        /// <summary>
        /// 味方の数が変わった
        /// </summary>
        public readonly record struct CountChanged(int Count);

        /// <summary>
        /// 攻撃を起こす
        /// </summary>
        public readonly record struct Attacked(float Atk);
    }
}

/// <summary>
/// 付き従う味方の状態定義
/// </summary>
[StateDiagram]
public abstract partial record CompanionState : LogicBlockState
{
    /// <summary>
    /// 今の威力
    /// </summary>
    protected float Atk => Get<CompanionLogic.Settings>().AtkOf(Get<IBattleRepo>().Research.Value);

    /// <summary>
    /// いない
    /// </summary>
    public record Absent : CompanionState, IGet<CompanionLogic.Input.Joined>
    {
        private AutoValue<ResearchBonus>.Binding? _researchBinding;

        public Absent()
        {
            this.OnEnter(() =>
            {
                Output(new CompanionLogic.Output.PresenceChanged(false));
                _researchBinding = Get<IBattleRepo>().Research.Bind();
                _researchBinding.OnValue(_ => OnResearchChanged());
            });
            this.OnExit(() =>
            {
                _researchBinding?.Dispose();
                _researchBinding = null;
            });
        }

        private void OnResearchChanged()
        {
            if (Atk > 0f && !Get<IBattleRepo>().ShipSunk.Value)
            {
                Input(new CompanionLogic.Input.Joined());
            }
        }

        public Type On(in CompanionLogic.Input.Joined input) => To<Following>();
    }

    /// <summary>
    /// 船に付き従っている
    /// </summary>
    public record Following : CompanionState, IGet<CompanionLogic.Input.Process>, IGet<CompanionLogic.Input.ShipSunk>
    {
        /// <summary>
        /// 次の攻撃までの時間（OnEnterで初期化する）
        /// </summary>
        private float _wait;

        /// <summary>
        /// 今の数（OnEnterで初期化する）
        /// </summary>
        private int _count;

        private AutoValue<bool>.Binding? _sunkBinding;

        private AutoValue<ResearchBonus>.Binding? _researchBinding;

        public Following()
        {
            this.OnEnter(() =>
            {
                _wait = 0f;
                _count = 0;
                Output(new CompanionLogic.Output.PresenceChanged(true));
                _researchBinding = Get<IBattleRepo>().Research.Bind();
                _researchBinding.OnValue(OnResearchChanged);
                _sunkBinding = Get<IBattleRepo>().ShipSunk.Bind();
                _sunkBinding.OnValue(OnSunkChanged);
            });
            this.OnExit(() =>
            {
                _sunkBinding?.Dispose();
                _sunkBinding = null;
                _researchBinding?.Dispose();
                _researchBinding = null;
            });
        }

        private void OnResearchChanged(ResearchBonus bonus)
        {
            int count = Get<CompanionLogic.Settings>().CountOf?.Invoke(bonus) ?? 1;
            if (count != _count)
            {
                _count = count;
                Output(new CompanionLogic.Output.CountChanged(count));
            }
        }

        private void OnSunkChanged(bool sunk)
        {
            if (sunk)
            {
                Input(new CompanionLogic.Input.ShipSunk());
            }
        }

        public Type On(in CompanionLogic.Input.ShipSunk input) => To<Absent>();

        public Type On(in CompanionLogic.Input.Process input)
        {
            _wait -= input.Delta;
            if (_wait <= 0f)
            {
                _wait += Get<CompanionLogic.Settings>().Interval;
                Output(new CompanionLogic.Output.Attacked(Atk));
            }
            return ToSelf();
        }
    }
}
