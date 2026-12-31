namespace EternalJourney.Skills.State;

using System;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Skill;

/// <summary>
/// スキルロジックインターフェース
/// </summary>
public interface ISkillLogic : ILogicBlock;

/// <summary>
/// スキルロジック（どのスキルも同じ仕組みで動く）。
/// 発動すると瞬間の効果を起こし、時間で切れる効果があれば掛ける。効果が続く間にもう一度発動すると、終わってから続けて発動する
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
        /// SPスキルの「総動員」で、続けて発動する（Repo から通知）
        /// </summary>
        public readonly record struct Mobilized(int Runs);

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
public abstract partial record SkillState : LogicBlockState, IGet<SkillLogic.Input.Mobilized>
{
    public SkillState()
    {
        this.OnEnter(() => Get<IBattleRepo>().SkillsMobilized += OnMobilized);
        this.OnExit(() => Get<IBattleRepo>().SkillsMobilized -= OnMobilized);
    }

    private void OnMobilized(int runs) => Input(new SkillLogic.Input.Mobilized(runs));

    /// <summary>
    /// 待ち時間に関係なく、続けて発動する
    /// </summary>
    public Type On(in SkillLogic.Input.Mobilized input)
    {
        if (this is Active current)
        {
            current.Reserve(input.Runs);
            return ToSelf();
        }
        Get<Active>().FirstReserve = input.Runs - 1;
        return To<Active>();
    }

    /// <summary>
    /// 発動していない
    /// </summary>
    public record Inactive : SkillState, IGet<SkillLogic.Input.Activate>
    {
        public Inactive()
        {
            this.OnEnter(() => Output(new SkillLogic.Output.ProcessingChanged(false)));
        }

        public Type On(in SkillLogic.Input.Activate input) => To<Active>();
    }

    /// <summary>
    /// 発動している
    /// </summary>
    public record Active : SkillState, IGet<SkillLogic.Input.Activate>, IGet<SkillLogic.Input.Process>
    {
        /// <summary>
        /// 毎秒の回復の間隔（秒）
        /// </summary>
        private const float REGEN_INTERVAL = 1f;

        /// <summary>
        /// 瞬間の効果だけのスキルを、続けて発動するときの間（秒）
        /// </summary>
        private const float INSTANT_DURATION = 0.6f;

        /// <summary>
        /// 続けて発動する予約の上限
        /// </summary>
        private const int MAX_RESERVE = 2;

        /// <summary>
        /// 発動した時点で、続けて発動する回数（遷移する前に設定する。進入時に使い切る）
        /// </summary>
        public int FirstReserve { get; set; }

        // 可変の値は OnEnter で初期化する
        private int _reserved;
        private float _remaining;
        private float _regenElapsed;

        public Active()
        {
            this.OnEnter(() =>
            {
                _reserved = 0;
                Reserve(FirstReserve);
                FirstReserve = 0;
                Begin();
                Output(new SkillLogic.Output.ProcessingChanged(true));
            });
            this.OnExit(() => Get<IBattleRepo>().SetBuff(Source, default));
        }

        private string Source => Get<SkillDefinition>().Type.ToString();

        /// <summary>
        /// 今の発動が終わった後の、続けての発動を予約する
        /// </summary>
        public void Reserve(int runs) => _reserved = Math.Min(MAX_RESERVE, _reserved + runs);

        /// <summary>
        /// 1回分の発動
        /// </summary>
        private void Begin()
        {
            SkillDefinition def = Get<SkillDefinition>();
            IBattleRepo battleRepo = Get<IBattleRepo>();
            // 研究の効果延長は、発動した時点のものを使う
            _remaining = def.Duration > 0f ? def.Duration + (def.CanExtend ? battleRepo.Research.Value.BuffDuration : 0f) : INSTANT_DURATION;
            _regenElapsed = 0f;
            battleRepo.SetBuff(Source, def.Buff);
            if (def.Shell > 0f)
            {
                battleRepo.RequestShipShell(def.Shell);
            }
            if (def.Ignites)
            {
                // 起爆で敵が倒れると一覧が変わるので、写してから回す
                foreach (IStatusTarget target in battleRepo.Status.Targets.ToArray())
                {
                    battleRepo.Status.Ignite(target);
                }
            }
            if (def.Assists)
            {
                battleRepo.StartAssist(def.Type, _remaining);
            }
        }

        public Type On(in SkillLogic.Input.Activate input)
        {
            Reserve(1);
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
            if (_reserved <= 0)
            {
                return To<Inactive>();
            }
            _reserved--;
            Begin();
            return ToSelf();
        }

        private void Regenerate(float delta)
        {
            float amount = Get<SkillDefinition>().Buff.Regen;
            if (amount <= 0f)
            {
                return;
            }
            _regenElapsed += delta;
            if (_regenElapsed >= REGEN_INTERVAL)
            {
                _regenElapsed -= REGEN_INTERVAL;
                // 満タンのときの余りは、追加HPになる
                Get<IBattleRepo>().RequestShipHeal(amount, overflowToShell: true);
            }
        }
    }
}
