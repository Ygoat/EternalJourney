namespace EternalJourney.SpSkillEffectArea.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.StatusEffect;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Game.Domain;
using Godot;

/// <summary>
/// SPスキルロジックインターフェース
/// </summary>
public interface ISpSkillLogic : ILogicBlock;

/// <summary>
/// SPスキルロジック。
/// 発動すると、選んだSPスキルの衝撃波・回復などをすぐに起こし、
/// 続きの衝撃波・降り注ぐ爆発・時間で切れる効果があれば、終わるまで面倒を見る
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
    /// 続けて出す衝撃波の間隔（秒。前の波が広がり切ってから次を出す）
    /// </summary>
    public const float WAVE_INTERVAL = 1.15f;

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
        /// 降り注ぐ爆発の落ちる場所が決まった
        /// </summary>
        public readonly record struct BlastAimed(Vector2 Position);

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
        /// 降り注ぐ爆発の、次の1発の狙いを付ける
        /// </summary>
        public readonly record struct AimBlast;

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
    IGet<SpSkillLogic.Input.Activated>, IGet<SpSkillLogic.Input.EnemyTouched>, IGet<SpSkillLogic.Input.BlastAimed>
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
        if (def.Heal > 0f)
        {
            battleRepo.RequestShipHeal(def.Heal);
        }
        if (def.RefreshSkills)
        {
            battleRepo.RequestSkillRefresh();
        }
        if (!def.TakesTime)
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
        StatusEffectReceiverManager status = enemy.StatusEffectReceiverManager;
        // 状態異常を先に掛ける（倒した敵の誘爆などが、この波の毒で起きるように）
        ApplyStatus<PoisonEffect>(status, burst.Poison, burst.StatusDuration);
        ApplyStatus<StunEffect>(status, burst.Stun, burst.StatusDuration);
        ApplyStatus<HackEffect>(status, burst.Hack, burst.StatusDuration);
        ApplyStatus<SparkEffect>(status, burst.Spark, burst.StatusDuration);
        if (burst.LeechPerHit > 0f)
        {
            battleRepo.RequestShipRepair(burst.LeechPerHit);
        }
        if (burst.Damage > 0f)
        {
            enemy.TakeDamage(battleRepo.CalcSpSkillDamage(burst.Damage) * (enemy.IsBoss ? burst.BossMultiplier : 1f), DamageKind.Sp);
        }
        return ToSelf();
    }

    private static void ApplyStatus<T>(StatusEffectReceiverManager status, bool enabled, float duration) where T : TimedStatusEffect
    {
        if (enabled)
        {
            status.Get<T>()?.Apply(duration);
        }
    }

    /// <summary>
    /// 狙いの付いた場所で爆発を起こす
    /// </summary>
    public Type On(in SpSkillLogic.Input.BlastAimed input)
    {
        if (Get<SpSkillLogic.Data>().Definition?.Barrage is SpBarrage barrage)
        {
            IBattleRepo battleRepo = Get<IBattleRepo>();
            battleRepo.RequestBlast(new BlastRequest(input.Position, barrage.Radius, battleRepo.CalcSpSkillDamage(barrage.Damage), Heavy: true));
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
    /// 効果中（続きの衝撃波・降り注ぐ爆発・時間で切れる効果）
    /// </summary>
    public record Effecting : SpSkillState, IGet<SpSkillLogic.Input.Process>
    {
        // 可変の値は Restart で初期化する
        private float _elapsed;
        private int _wavesLeft;
        private int _blastsLeft;
        private float _nextBlast;
        private float _nextRegen;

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
            _elapsed = 0f;
            _wavesLeft = (def?.Burst?.Waves ?? 1) - 1;
            _blastsLeft = def?.Barrage?.Count ?? 0;
            _nextBlast = 0f;
            _nextRegen = 1f;
            Get<IBattleRepo>().SetBuff(SpSkillLogic.BUFF_SOURCE, def?.Buff ?? default);
        }

        public Type On(in SpSkillLogic.Input.Process input)
        {
            if (Get<SpSkillLogic.Data>().Definition is not SpSkillDefinition def)
            {
                return To<Ready>();
            }
            _elapsed += (float)input.Delta;
            IBattleRepo battleRepo = Get<IBattleRepo>();
            if (def.Burst is SpBurst burst && _wavesLeft > 0 && _elapsed >= (burst.Waves - _wavesLeft) * SpSkillLogic.WAVE_INTERVAL)
            {
                _wavesLeft--;
                Output(new SpSkillLogic.Output.ShowWave(def.Tone));
                Output(new SpSkillLogic.Output.Burst());
            }
            while (def.Barrage is SpBarrage barrage && _blastsLeft > 0 && _elapsed >= _nextBlast)
            {
                _blastsLeft--;
                _nextBlast += barrage.Interval;
                Output(new SpSkillLogic.Output.AimBlast());
            }
            if (def.Buff.Regen > 0f && _elapsed >= _nextRegen && _nextRegen <= def.BuffDuration)
            {
                _nextRegen += 1f;
                battleRepo.RequestShipHeal(def.Buff.Regen);
            }
            if (_elapsed < def.BuffDuration)
            {
                return ToSelf();
            }
            battleRepo.SetBuff(SpSkillLogic.BUFF_SOURCE, default);
            return _wavesLeft > 0 || _blastsLeft > 0 ? ToSelf() : To<Ready>();
        }
    }
}
