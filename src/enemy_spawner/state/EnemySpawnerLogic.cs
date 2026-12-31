namespace EternalJourney.EnemySpawner.State;

using System;
using System.Collections.Generic;
using System.Linq;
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
        /// 次に出す敵（空きを待つ間に選び直すと、小さい隊ばかり出てしまうため覚えておく。null ならまだ選んでいない）
        /// </summary>
        public EnemyKind? Next { get; set; }

        /// <summary>
        /// 今いる雑魚の数
        /// </summary>
        public int Alive { get; set; }

        /// <summary>
        /// あと何体の雑魚を出せるか
        /// </summary>
        public int Room => Math.Max(0, EnemyWave.MAX_ALIVE - Alive);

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

        /// <summary>
        /// これから出すボスの順番（空になったら混ぜ直す）
        /// </summary>
        public Queue<BossKind> Bosses { get; } = new();
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 物理フレーム
        /// </summary>
        /// <param name="Delta">経過時間（秒）</param>
        /// <param name="Alive">今いる雑魚の数</param>
        public readonly record struct PhysicsProcess(float Delta, int Alive);

        /// <summary>
        /// ボスを倒した
        /// </summary>
        public readonly record struct BossDefeated;

        /// <summary>
        /// ボスが増援を呼んだ
        /// </summary>
        public readonly record struct Reinforce(EnemyKind Kind);

        /// <summary>
        /// 倒した敵が分かれる
        /// </summary>
        /// <param name="Kind">分かれて出る敵</param>
        /// <param name="Count">数</param>
        /// <param name="Position">倒した位置</param>
        public readonly record struct Split(EnemyKind Kind, int Count, Godot.Vector2 Position);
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
        /// 倒した敵の位置から、分かれた敵を出す
        /// </summary>
        public readonly record struct SpawnSplit(EnemyKind Kind, EnemyBuff Buff, IReadOnlyList<Godot.Vector2> Offsets, Godot.Vector2 Position);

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
    protected void Advance(in EnemySpawnerLogic.Input.PhysicsProcess input, float spawnRate)
    {
        if (IsOver)
        {
            return;
        }
        EnemySpawnerLogic.Clock clock = Get<EnemySpawnerLogic.Clock>();
        clock.Elapsed += input.Delta;
        clock.Alive = input.Alive;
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
        clock.SinceSpawn += input.Delta * spawnRate;
        if (clock.SinceSpawn < EnemyWave.SpawnInterval(level))
        {
            return;
        }
        Random random = Get<Random>();
        StageDefinition stage = Get<IBattleRepo>().Stage;
        EnemyKind kind = clock.Next ??= EnemyWave.PickKind(level, random, stage);
        // 隊は途中で切らず、全員が入る空きができるまで待つ
        if (EnemyWave.GroupSize(kind, level) > clock.Room)
        {
            return;
        }
        clock.SinceSpawn = 0f;
        clock.Next = null;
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
    /// 交戦中（どの場面でも、倒した敵の分裂を受け持つ）
    /// </summary>
    public abstract record Fighting : EnemySpawnerState, IGet<EnemySpawnerLogic.Input.Split>
    {
        protected Fighting()
        {
            // この型で登録した OnEnter / OnExit は、交戦中の状態どうしの行き来では呼ばれない
            this.OnEnter(() => Get<IBattleRepo>().EnemyDestroyed += OnSplitterDestroyed);
            this.OnExit(() => Get<IBattleRepo>().EnemyDestroyed -= OnSplitterDestroyed);
        }

        private void OnSplitterDestroyed(IBaseEnemy enemy)
        {
            if (EnemyWave.SplitOf(enemy.Species) is (EnemyKind kind, int count))
            {
                Input(new EnemySpawnerLogic.Input.Split(kind, count, enemy.GlobalPosition));
            }
        }

        public Type On(in EnemySpawnerLogic.Input.Split input)
        {
            if (!IsOver)
            {
                EnemyBuff buff = EnemyWave.RollBuff(Get<EnemySpawnerLogic.Clock>().Level, Get<Random>(), Get<IBattleRepo>().Stage);
                Output(new EnemySpawnerLogic.Output.SpawnSplit(input.Kind, buff, EnemyWave.SplitOffsets(input.Count), input.Position));
            }
            return ToSelf();
        }
    }

    /// <summary>
    /// 通常（雑魚が出続ける。時間が来たら WARNING へ）
    /// </summary>
    public record Running : Fighting, IGet<EnemySpawnerLogic.Input.PhysicsProcess>
    {
        public Type On(in EnemySpawnerLogic.Input.PhysicsProcess input)
        {
            Advance(input, 1f);
            EnemySpawnerLogic.Clock clock = Get<EnemySpawnerLogic.Clock>();
            return clock.Elapsed >= clock.NextBossTime ? To<Warning>() : ToSelf();
        }
    }

    /// <summary>
    /// ボス接近の警告中（雑魚は出さない）
    /// </summary>
    public record Warning : Fighting, IGet<EnemySpawnerLogic.Input.PhysicsProcess>
    {
        private float _elapsed;

        public Warning()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                Get<IBattleRepo>().NotifyBossWarning(NextBoss());
            });
        }

        public Type On(in EnemySpawnerLogic.Input.PhysicsProcess input)
        {
            Advance(input, 0f);
            _elapsed += input.Delta;
            if (IsOver || _elapsed < EnemyWave.WARNING_DURATION)
            {
                return ToSelf();
            }
            EnemySpawnerLogic.Clock clock = Get<EnemySpawnerLogic.Clock>();
            StageDefinition stage = Get<IBattleRepo>().Stage;
            Output(new EnemySpawnerLogic.Output.SpawnBoss(Get<IBattleRepo>().CurrentBoss, EnemyWave.BossBuff(clock.BossCount, clock.Level, stage)));
            clock.BossCount++;
            // 耐久ゲージを満タンで出す
            Get<IBattleRepo>().NotifyBossHpChanged(1f, 1f);
            return To<BossFight>();
        }

        /// <summary>
        /// 次に出すボス。ステージの3体を、順番を混ぜて1回ずつ出す（混ぜ直した直後も、同じボスは続けない）
        /// </summary>
        private BossKind NextBoss()
        {
            Queue<BossKind> bosses = Get<EnemySpawnerLogic.Clock>().Bosses;
            if (bosses.Count == 0)
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                bool again = battleRepo.BossDefeatedCount > 0;
                foreach (BossKind boss in EnemyWave.ShuffleBosses(battleRepo.Stage.Bosses, again ? battleRepo.CurrentBoss : null, Get<Random>()))
                {
                    bosses.Enqueue(boss);
                }
            }
            return bosses.Dequeue();
        }
    }

    /// <summary>
    /// ボス戦（雑魚は控えめに出す。ボスを倒したら通常に戻る）
    /// </summary>
    public record BossFight : Fighting,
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
            Advance(input, EnemyWave.BOSS_FIGHT_SPAWN_RATE);
            return ToSelf();
        }

        private void OnReinforcementRequested(EnemyKind kind) => Input(new EnemySpawnerLogic.Input.Reinforce(kind));

        public Type On(in EnemySpawnerLogic.Input.Reinforce input)
        {
            EnemySpawnerLogic.Clock clock = Get<EnemySpawnerLogic.Clock>();
            // 増援は、空きの数だけ来る
            Godot.Vector2[] offsets = EnemyWave.ReinforcementOffsets(input.Kind).Take(clock.Room).ToArray();
            if (offsets.Length > 0)
            {
                Output(new EnemySpawnerLogic.Output.SpawnEnemy(
                    input.Kind, EnemyWave.RollBuff(clock.Level, Get<Random>(), Get<IBattleRepo>().Stage), offsets));
            }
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
