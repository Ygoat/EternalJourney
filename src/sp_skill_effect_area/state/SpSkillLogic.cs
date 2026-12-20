namespace EternalJourney.SpSkillEffectArea.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Game.Domain;

/// <summary>
/// SPスキルロジックインターフェース
/// </summary>
public interface ISpSkillLogic : ILogicBlock;

/// <summary>
/// SPスキルロジック
/// 選択されたSPスキルの衝撃波（ダメージ・状態異常）を発生させ、
/// デバフ・バリアなど時間で切れる効果があれば持続時間の間だけ掛ける
/// </summary>
[Meta]
public partial class SpSkillLogic : LogicBlock, ISpSkillLogic
{
    public SpSkillLogic()
    {
        // ステートを事前確保
        Set(new SpSkillState.Ready());
        Set(new SpSkillState.Effecting());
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
        /// 衝撃波の発生
        /// </summary>
        /// <param name="Damage">命中した敵へのダメージ（研究効果込み）</param>
        /// <param name="Stun">命中した敵をスタンさせるか</param>
        /// <param name="Hack">命中した敵をハッキングするか</param>
        /// <param name="Spark">命中した敵を感電させるか</param>
        /// <param name="StatusDuration">ハッキング・感電の持続時間（秒）</param>
        public readonly record struct Burst(float Damage, bool Stun, bool Hack = false, bool Spark = false, float StatusDuration = 0f);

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
public abstract partial record SpSkillState : LogicBlockState, IGet<SpSkillLogic.Input.Activated>
{
    public SpSkillState()
    {
        this.OnEnter(() => Get<IBattleRepo>().SPActivated += OnActivated);
        this.OnExit(() => Get<IBattleRepo>().SPActivated -= OnActivated);
    }

    private void OnActivated() => Input(new SpSkillLogic.Input.Activated());

    /// <summary>
    /// 発動処理（どの状態でも衝撃波を出し、時間で切れる効果があれば掛け直す）
    /// </summary>
    public Type On(in SpSkillLogic.Input.Activated input)
    {
        SpSkillDefinition def = SpSkillCatalog.Get(Get<IGameRepo>().SelectedSpSkill);
        IBattleRepo battleRepo = Get<IBattleRepo>();
        if (def.HasBurst)
        {
            Output(new SpSkillLogic.Output.Burst(
                battleRepo.CalcSpSkillDamage(def.Damage), def.Stun, def.Hack, def.Spark, def.StatusDuration));
        }
        if (!def.HasTimedEffect)
        {
            return ToSelf();
        }
        Effecting effecting = Get<Effecting>();
        effecting.Definition = def;
        if (this is Effecting current)
        {
            // 効果中の再発動は同じ状態への遷移で OnEnter が走らないため、ここで掛け直す
            current.Restart();
            return ToSelf();
        }
        return To<Effecting>();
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
    /// 効果中（敵へのデバフ・船のバリア。それぞれの持続時間で切れる）
    /// </summary>
    public record Effecting : SpSkillState, IGet<SpSkillLogic.Input.Process>
    {
        public SpSkillDefinition? Definition { get; set; }

        private float _elapsed;

        public Effecting()
        {
            this.OnEnter(() =>
            {
                Restart();
                Output(new SpSkillLogic.Output.ProcessingChanged(true));
            });
            this.OnExit(() =>
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                battleRepo.SetEnemyDebuff(1f, 1f);
                battleRepo.SetShipBarrier(false);
            });
        }

        /// <summary>
        /// 効果を掛け直す（経過時間を戻す）
        /// </summary>
        public void Restart()
        {
            _elapsed = 0f;
            if (Definition is not SpSkillDefinition def)
            {
                return;
            }
            IBattleRepo battleRepo = Get<IBattleRepo>();
            if (def.HasDebuff)
            {
                battleRepo.SetEnemyDebuff(def.EnemyAtkMultiplier, def.EnemyFireIntervalMultiplier);
            }
            if (def.HasBarrier)
            {
                battleRepo.SetShipBarrier(true);
            }
        }

        public Type On(in SpSkillLogic.Input.Process input)
        {
            _elapsed += (float)input.Delta;
            if (Definition is not SpSkillDefinition def)
            {
                return To<Ready>();
            }
            IBattleRepo battleRepo = Get<IBattleRepo>();
            if (def.HasDebuff && _elapsed >= def.DebuffDuration)
            {
                battleRepo.SetEnemyDebuff(1f, 1f);
            }
            if (def.HasBarrier && _elapsed >= def.BarrierDuration)
            {
                battleRepo.SetShipBarrier(false);
            }
            return _elapsed >= Math.Max(def.DebuffDuration, def.BarrierDuration) ? To<Ready>() : ToSelf();
        }
    }
}
