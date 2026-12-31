namespace EternalJourney.SpSkillEffectArea.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Game.Domain;

/// <summary>
/// SPスキルロジックインターフェース
/// </summary>
public interface ISpSkillLogic : ILogicBlock;

/// <summary>
/// SPスキルロジック。
/// 発動すると、選んだSPスキルの衝撃波や総動員をすぐに起こし、時間で切れる効果があれば、終わるまで面倒を見る
/// </summary>
[Meta]
public partial class SpSkillLogic : LogicBlock, ISpSkillLogic
{
    public SpSkillLogic()
    {
        // ステートを事前確保
        Set(new SpSkillState.Ready());
        Set(new SpSkillState.Effecting());
        Set(new Data());
    }

    /// <summary>
    /// 時間で切れる効果の掛け元の名前
    /// </summary>
    public const string BUFF_SOURCE = "SpSkill";

    /// <summary>
    /// ステートどうしで共有する値
    /// </summary>
    public sealed class Data
    {
        /// <summary>
        /// 最後に発動したSPスキル
        /// </summary>
        public SpSkillDefinition? Definition { get; set; }
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// SPスキル発動（Repo から通知）
        /// </summary>
        public readonly record struct Activated;

        /// <summary>
        /// 衝撃波が敵に触れた
        /// </summary>
        public readonly record struct EnemyTouched(IBaseEnemy Enemy);

        /// <summary>
        /// フレーム処理
        /// </summary>
        public readonly record struct Process(double Delta);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 衝撃波を広げる
        /// </summary>
        public readonly record struct Burst;

        /// <summary>
        /// 衝撃波の輪を見せる（衝撃波のない SP でも、発動の合図として出す）
        /// </summary>
        /// <param name="Tone">色合い</param>
        public readonly record struct ShowWave(EffectTone Tone);

        /// <summary>
        /// 効果中のフレーム処理の要否
        /// </summary>
        public readonly record struct ProcessingChanged(bool Enabled);
    }
}

/// <summary>
/// SPスキル状態定義
/// </summary>
[StateDiagram]
public abstract partial record SpSkillState : LogicBlockState,
    IGet<SpSkillLogic.Input.Activated>, IGet<SpSkillLogic.Input.EnemyTouched>
{
    public SpSkillState()
    {
        this.OnEnter(() => Get<IBattleRepo>().SPActivated += OnActivated);
        this.OnExit(() => Get<IBattleRepo>().SPActivated -= OnActivated);
    }

    private void OnActivated() => Input(new SpSkillLogic.Input.Activated());

    /// <summary>
    /// 発動処理（どの状態でも最初の衝撃波を出し、続く効果があれば掛け直す）
    /// </summary>
    public Type On(in SpSkillLogic.Input.Activated input)
    {
        SpSkillDefinition def = SpSkillCatalog.Get(Get<IGameRepo>().SelectedSpSkill);
        Get<SpSkillLogic.Data>().Definition = def;
        IBattleRepo battleRepo = Get<IBattleRepo>();
        Output(new SpSkillLogic.Output.ShowWave(def.Tone));
        if (def.Burst != null)
        {
            Output(new SpSkillLogic.Output.Burst());
        }
        if (def.MobilizeRuns > 0)
        {
            battleRepo.MobilizeSkills(def.MobilizeRuns);
        }
        if (def.BuffDuration <= 0f)
        {
            return ToSelf();
        }
        if (this is Effecting current)
        {
            // 効果中の再発動は同じ状態への遷移で OnEnter が走らないため、ここで掛け直す
            current.Restart();
            return ToSelf();
        }
        return To<Effecting>();
    }

    /// <summary>
    /// 衝撃波が触れた敵にダメージと状態異常を与える
    /// </summary>
    public Type On(in SpSkillLogic.Input.EnemyTouched input)
    {
        if (Get<SpSkillLogic.Data>().Definition?.Burst is not SpBurst burst)
        {
            return ToSelf();
        }
        IBattleRepo battleRepo = Get<IBattleRepo>();
        IBaseEnemy enemy = input.Enemy;
        if (burst.Forces is StatusElement element)
        {
            // SP威力は、状態異常を与える SP でも、その威力として効く
            battleRepo.Status.ForceLv3(enemy.StatusHost, element, battleRepo.CalcSpSkillDamage(1f + battleRepo.Research.Value.StatusPowerRate));
        }
        if (burst.Damage > 0f)
        {
            enemy.TakeDamage(battleRepo.CalcSpSkillDamage(burst.Damage), DamageKind.Sp);
        }
        return ToSelf();
    }

    /// <summary>
    /// 待機
    /// </summary>
    public record Ready : SpSkillState
    {
        public Ready()
        {
            this.OnEnter(() => Output(new SpSkillLogic.Output.ProcessingChanged(false)));
        }
    }

    /// <summary>
    /// 時間で切れる効果が掛かっている
    /// </summary>
    public record Effecting : SpSkillState, IGet<SpSkillLogic.Input.Process>
    {
        /// <summary>
        /// 残り時間（Restart で初期化する）
        /// </summary>
        private float _remaining;

        public Effecting()
        {
            this.OnEnter(() =>
            {
                Restart();
                Output(new SpSkillLogic.Output.ProcessingChanged(true));
            });
            this.OnExit(() => Get<IBattleRepo>().SetBuff(SpSkillLogic.BUFF_SOURCE, default));
        }

        /// <summary>
        /// 効果を掛け直す（経過時間を戻す）
        /// </summary>
        public void Restart()
        {
            SpSkillDefinition? def = Get<SpSkillLogic.Data>().Definition;
            _remaining = def?.BuffDuration ?? 0f;
            Get<IBattleRepo>().SetBuff(SpSkillLogic.BUFF_SOURCE, def?.Buff ?? default);
        }

        public Type On(in SpSkillLogic.Input.Process input)
        {
            _remaining -= (float)input.Delta;
            return _remaining > 0f ? ToSelf() : To<Ready>();
        }
    }
}
