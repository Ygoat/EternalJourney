namespace EternalJourney.EnemySpawner.State;

using System;
using System.Collections.Generic;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Cores.Models.Stages;
using EternalJourney.Enemy.Base;

/// <summary>
/// 敵の出現ロジックインターフェース
/// </summary>
public interface IEnemySpawnerLogic : ILogicBlock;

/// <summary>
/// 敵の出現ロジック。経過時間で脅威レベルを上げ、出す敵の種類・頻度・強化を決める。
/// 一定時間ごとに WARNING を出してボスを出現させ、倒されるまでは雑魚の出現を抑える
/// </summary>
[Meta]
public partial class EnemySpawnerLogic : LogicBlock, IEnemySpawnerLogic
{
    public EnemySpawnerLogic()
    {
        // ステートを事前確保
        Set(new EnemySpawnerState.Standby());
        Set(new EnemySpawnerState.Running());
        Set(new EnemySpawnerState.Warning());
        Set(new EnemySpawnerState.BossFight());
        Set(new Clock());
    }

    /// <summary>
    /// 状態をまたいで進む時間の記録
    /// </summary>
    public sealed class Clock
    {
        /// <summary>
        /// バトル開始からの経過時間（秒）
        /// </summary>
        public float Elapsed { get; set; }

        /// <summary>
        /// 前の雑魚を出してからの時間（秒）
        /// </summary>
        public float SinceSpawn { get; set; }

        /// <summary>
        /// 現在の脅威レベル
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// 次のボスが来る経過時間（秒）
        /// </summary>
        public float NextBossTime { get; set; } = EnemyWave.FIRST_BOSS_TIME;

        /// <summary>
        /// これまでに出したボスの数
        /// </summary>
        public int BossCount { get; set; }
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 物理フレーム
        /// </summary>
        public readonly record struct PhysicsProcess(float Delta);

        /// <summary>
        /// ボスを倒した
        /// </summary>
        public readonly record struct BossDefeated;

        /// <summary>
        /// ボスが増援を呼んだ
        /// </summary>
        public readonly record struct Reinforce(EnemyKind Kind);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 雑魚を出す
        /// </summary>
        /// <param name="Kind">種類</param>
        /// <param name="Buff">強化</param>
        /// <param name="Offsets">隊形（出現位置からのずれ。数だけ出す）</param>
        public readonly record struct SpawnEnemy(EnemyKind Kind, EnemyBuff Buff, IReadOnlyList<Godot.Vector2> Offsets);

        /// <summary>
        /// ボスを出す
        /// </summary>
        public readonly record struct SpawnBoss(BossKind Kind, EnemyBuff Buff);
    }
}

/// <summary>
/// 敵の出現状態定義
/// </summary>
[StateDiagram]
public abstract partial record EnemySpawnerState : LogicBlockState
{
    /// <summary>
    /// 船が撃墜されて戦いが終わったか（もう敵を出さず、時間も進めない）
    /// </summary>
    protected bool IsOver => Get<IBattleRepo>().ShipSunk.Value;

    /// <summary>
    /// 時間を進め、脅威レベルの更新と雑魚の出現を行う（状態ごとに出現の頻度を変える）
    /// </summary>
    protected void Advance(float delta, float spawnRate)
    {
        if (IsOver)
        {
            return;
        }
        EnemySpawnerLogic.Clock clock = Get<EnemySpawnerLogic.Clock>();
        clock.Elapsed += delta;
        int level = EnemyWave.LevelAt(clock.Elapsed);
        if (level != clock.Level)
        {
            clock.Level = level;
            Get<IBattleRepo>().SetThreatLevel(level);
        }
        if (spawnRate <= 0f)
        {
            return;
        }
        clock.SinceSpawn += delta * spawnRate;
        if (clock.SinceSpawn < EnemyWave.SpawnInterval(level))
        {
            return;
        }
        clock.SinceSpawn = 0f;
        Random random = Get<Random>();
        StageDefinition stage = Get<IBattleRepo>().Stage;
        EnemyKind kind = EnemyWave.PickKind(level, random, stage);
        Output(new EnemySpawnerLogic.Output.SpawnEnemy(
            kind, EnemyWave.RollBuff(kind, level, random, stage), EnemyWave.FormationOffsets(kind, level)));
    }

    /// <summary>
    /// 交戦が始まるのを待つ（時間も進めない）
    /// </summary>
    public record Standby : EnemySpawnerState, IGet<EnemySpawnerLogic.Input.PhysicsProcess>
    {
        public Type On(in EnemySpawnerLogic.Input.PhysicsProcess input)
        {
            if (!Get<IBattleRepo>().Engaged.Value)
            {
                return ToSelf();
            }
            // 交戦が始まったら、最初の敵はすぐに出す
            Get<EnemySpawnerLogic.Clock>().SinceSpawn = EnemyWave.SpawnInterval(0);
            return To<Running>();
        }
    }

    /// <summary>
    /// 通常（雑魚が出続ける。時間が来たら WARNING へ）
    /// </summary>
    public record Running : EnemySpawnerState, IGet<EnemySpawnerLogic.Input.PhysicsProcess>
    {
        public Type On(in EnemySpawnerLogic.Input.PhysicsProcess input)
        {
            Advance(input.Delta, 1f);
            EnemySpawnerLogic.Clock clock = Get<EnemySpawnerLogic.Clock>();
            return clock.Elapsed >= clock.NextBossTime ? To<Warning>() : ToSelf();
        }
    }

    /// <summary>
    /// ボス接近の警告中（雑魚は出さない）
    /// </summary>
    public record Warning : EnemySpawnerState, IGet<EnemySpawnerLogic.Input.PhysicsProcess>
    {
        private float _elapsed;

        public Warning()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                Get<IBattleRepo>().NotifyBossWarning();
            });
        }

        public Type On(in EnemySpawnerLogic.Input.PhysicsProcess input)
        {
            Advance(input.Delta, 0f);
            _elapsed += input.Delta;
            if (IsOver || _elapsed < EnemyWave.WARNING_DURATION)
            {
                return ToSelf();
            }
            EnemySpawnerLogic.Clock clock = Get<EnemySpawnerLogic.Clock>();
            StageDefinition stage = Get<IBattleRepo>().Stage;
            Output(new EnemySpawnerLogic.Output.SpawnBoss(stage.Boss, EnemyWave.BossBuff(clock.BossCount, clock.Level, stage)));
            clock.BossCount++;
            // 耐久ゲージを満タンで出す
            Get<IBattleRepo>().NotifyBossHpChanged(1f, 1f);
            return To<BossFight>();
        }
    }

    /// <summary>
    /// ボス戦（雑魚は控えめに出す。ボスを倒したら通常に戻る）
    /// </summary>
    public record BossFight : EnemySpawnerState,
        IGet<EnemySpawnerLogic.Input.PhysicsProcess>,
        IGet<EnemySpawnerLogic.Input.Reinforce>,
        IGet<EnemySpawnerLogic.Input.BossDefeated>
    {
        public BossFight()
        {
            this.OnEnter(() => Get<IBattleRepo>().EnemyDestroyed += OnEnemyDestroyed);
            this.OnEnter(() => Get<IBattleRepo>().ReinforcementRequested += OnReinforcementRequested);
            this.OnExit(() => Get<IBattleRepo>().ReinforcementRequested -= OnReinforcementRequested);
            this.OnExit(() => Get<IBattleRepo>().EnemyDestroyed -= OnEnemyDestroyed);
        }

        private void OnEnemyDestroyed(IBaseEnemy enemy)
        {
            if (enemy.IsBoss)
            {
                Input(new EnemySpawnerLogic.Input.BossDefeated());
            }
        }

        public Type On(in EnemySpawnerLogic.Input.PhysicsProcess input)
        {
            Advance(input.Delta, EnemyWave.BOSS_FIGHT_SPAWN_RATE);
            return ToSelf();
        }

        private void OnReinforcementRequested(EnemyKind kind) => Input(new EnemySpawnerLogic.Input.Reinforce(kind));

        public Type On(in EnemySpawnerLogic.Input.Reinforce input)
        {
            Output(new EnemySpawnerLogic.Output.SpawnEnemy(
                input.Kind,
                EnemyWave.RollBuff(Get<EnemySpawnerLogic.Clock>().Level, Get<Random>(), Get<IBattleRepo>().Stage),
                EnemyWave.ReinforcementOffsets(input.Kind)));
            return ToSelf();
        }

        public Type On(in EnemySpawnerLogic.Input.BossDefeated input)
        {
            EnemySpawnerLogic.Clock clock = Get<EnemySpawnerLogic.Clock>();
            clock.NextBossTime = clock.Elapsed + EnemyWave.BOSS_INTERVAL;
            Get<IBattleRepo>().NotifyBossDefeated();
            return To<Running>();
        }
    }
}
