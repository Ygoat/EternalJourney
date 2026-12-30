namespace EternalJourney.Skills.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Skill;

/// <summary>
/// スキルロジックインターフェース
/// </summary>
public interface ISkillLogic : ILogicBlock;

/// <summary>
/// スキルロジック（どのスキルも同じ仕組みで動く）。
/// 発動すると瞬間の効果を起こし、時間で切れる効果があれば掛ける。効果が続く間にもう一度発動すると重なり、時間が来ると1回分ずつ減る
/// </summary>
[Meta]
public partial class SkillLogic : LogicBlock, ISkillLogic
{
    public SkillLogic()
    {
        // ステートを事前確保
        Set(new SkillState.Inactive());
        Set(new SkillState.Active());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 発動
        /// </summary>
        public readonly record struct Activate;

        /// <summary>
        /// フレーム処理（一時停止中は来ない）
        /// </summary>
        public readonly record struct Process(float Delta);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// フレーム処理の要否
        /// </summary>
        public readonly record struct ProcessingChanged(bool Enabled);
    }
}

/// <summary>
/// スキル状態定義
/// </summary>
[StateDiagram]
public abstract partial record SkillState : LogicBlockState
{
    /// <summary>
    /// 瞬間の効果を起こす
    /// </summary>
    private void ApplyInstant()
    {
        IBattleRepo battleRepo = Get<IBattleRepo>();
        SkillInstant instant = Get<SkillDefinition>().Instant;
        float heal = instant.Heal + (battleRepo.ShipMissingHp * instant.MissingHeal);
        if (heal > 0f)
        {
            battleRepo.RequestShipHeal(heal);
        }
        if (instant.Sp > 0f)
        {
            battleRepo.AddEnergy(instant.Sp);
        }
    }

    /// <summary>
    /// 掛かっていない
    /// </summary>
    public record Inactive : SkillState, IGet<SkillLogic.Input.Activate>
    {
        public Inactive()
        {
            this.OnEnter(() => Output(new SkillLogic.Output.ProcessingChanged(false)));
        }

        public Type On(in SkillLogic.Input.Activate input)
        {
            ApplyInstant();
            return Get<SkillDefinition>().Duration > 0f ? To<Active>() : ToSelf();
        }
    }

    /// <summary>
    /// 掛かっている
    /// </summary>
    public record Active : SkillState, IGet<SkillLogic.Input.Activate>, IGet<SkillLogic.Input.Process>
    {
        /// <summary>
        /// 毎秒の回復の間隔（秒）
        /// </summary>
        private const float REGEN_INTERVAL = 1f;

        // 可変の値は OnEnter で初期化する
        private int _stacks;
        private float _remaining;
        private float _regenElapsed;

        public Active()
        {
            this.OnEnter(() =>
            {
                _stacks = 1;
                _regenElapsed = 0f;
                Restart();
                Output(new SkillLogic.Output.ProcessingChanged(true));
            });
            this.OnExit(() => Get<IBattleRepo>().SetBuff(Source, default));
        }

        private string Source => Get<SkillDefinition>().Type.ToString();

        /// <summary>
        /// 今の重なりで掛け直し、残り時間を戻す
        /// </summary>
        private void Restart()
        {
            SkillDefinition def = Get<SkillDefinition>();
            IBattleRepo battleRepo = Get<IBattleRepo>();
            battleRepo.SetBuff(Source, def.Buff.Stacked(_stacks));
            // 研究の効果延長は、発動した時点のものを使う
            _remaining = def.Duration + (def.CanExtend ? battleRepo.Research.Value.BuffDuration : 0f);
        }

        public Type On(in SkillLogic.Input.Activate input)
        {
            ApplyInstant();
            _stacks = Math.Min(_stacks + 1, Get<SkillDefinition>().MaxStacks);
            Restart();
            return ToSelf();
        }

        public Type On(in SkillLogic.Input.Process input)
        {
            Regenerate(input.Delta);
            _remaining -= input.Delta;
            if (_remaining > 0f)
            {
                return ToSelf();
            }
            if (_stacks <= 1)
            {
                return To<Inactive>();
            }
            _stacks--;
            Restart();
            return ToSelf();
        }

        private void Regenerate(float delta)
        {
            float amount = Get<SkillDefinition>().Buff.Regen * _stacks;
            if (amount <= 0f)
            {
                return;
            }
            _regenElapsed += delta;
            if (_regenElapsed >= REGEN_INTERVAL)
            {
                _regenElapsed -= REGEN_INTERVAL;
                Get<IBattleRepo>().RequestShipHeal(amount);
            }
        }
    }
}
