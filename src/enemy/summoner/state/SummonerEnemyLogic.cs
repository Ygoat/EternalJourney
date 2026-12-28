namespace EternalJourney.Enemy.Summoner.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;

/// <summary>
/// 召喚型ボスの攻撃ロジックインターフェース
/// </summary>
public interface ISummonerEnemyLogic : ILogicBlock;

/// <summary>
/// 召喚型ボスの攻撃ロジック。盾を張って撃つ時間と、盾を下ろして増援を呼ぶ時間を繰り返す
/// （移動・被弾は StandardEnemyLogic が受け持つ）
/// </summary>
[Meta]
public partial class SummonerEnemyLogic : LogicBlock, ISummonerEnemyLogic
{
    public SummonerEnemyLogic()
    {
        // ステートを事前確保
        Set(new SummonerEnemyState.Idle());
        Set(new SummonerEnemyState.Guarding());
        Set(new SummonerEnemyState.Summoning());
    }

    /// <summary>
    /// 盾を張っている間に受けるダメージの倍率
    /// </summary>
    public const float GUARD_SCALE = 0.5f;

    /// <summary>
    /// 増援を呼んでいる間に受けるダメージの倍率（無防備）
    /// </summary>
    public const float OPEN_SCALE = 1.6f;

    /// <summary>
    /// 増援を呼び始めてから、最初の増援が来るまでの秒数と、その後の間隔
    /// </summary>
    public const float FIRST_CALL = 0.8f;

    public const float CALL_INTERVAL = 1.2f;

    /// <summary>
    /// 呼ぶ回数が増える耐久の割合
    /// </summary>
    public const float ENRAGE_RATIO = 0.5f;

    /// <summary>
    /// 呼ぶ敵（順に繰り返す）
    /// </summary>
    public static readonly EnemyKind[] Calls = { EnemyKind.Swarm, EnemyKind.Kamikaze };

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 出現した
        /// </summary>
        public readonly record struct Spawned;

        /// <summary>
        /// いなくなった（撃破）
        /// </summary>
        public readonly record struct Removed;

        /// <summary>
        /// 物理フレーム
        /// </summary>
        /// <param name="Delta">経過時間（秒）</param>
        /// <param name="HpRatio">残り耐久の割合</param>
        public readonly record struct PhysicsProcess(float Delta, float HpRatio);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 構えの変化
        /// </summary>
        /// <param name="Guarding">盾を張って撃っているか（false なら増援を呼んでいる）</param>
        /// <param name="DamageTakenScale">受けるダメージの倍率</param>
        public readonly record struct StanceChanged(bool Guarding, float DamageTakenScale);

        /// <summary>
        /// 増援を呼んだ（格納口を光らせる）
        /// </summary>
        public readonly record struct Called;
    }
}

/// <summary>
/// 召喚型ボスの攻撃の状態定義
/// </summary>
[StateDiagram]
public abstract partial record SummonerEnemyState : LogicBlockState
{
    /// <summary>
    /// 出現待ち
    /// </summary>
    public record Idle : SummonerEnemyState, IGet<SummonerEnemyLogic.Input.Spawned>
    {
        public Type On(in SummonerEnemyLogic.Input.Spawned input) => To<Guarding>();
    }

    /// <summary>
    /// 出現している間
    /// </summary>
    public abstract record Active : SummonerEnemyState, IGet<SummonerEnemyLogic.Input.Removed>
    {
        /// <summary>
        /// この状態に入ってからの時間（秒。OnEnterで初期化する）
        /// </summary>
        protected float Elapsed { get; set; }

        public Type On(in SummonerEnemyLogic.Input.Removed input) => To<Idle>();
    }

    /// <summary>
    /// 盾を張って撃つ
    /// </summary>
    public record Guarding : Active, IGet<SummonerEnemyLogic.Input.PhysicsProcess>
    {
        public Guarding()
        {
            this.OnEnter(() =>
            {
                Elapsed = 0f;
                Output(new SummonerEnemyLogic.Output.StanceChanged(true, SummonerEnemyLogic.GUARD_SCALE));
            });
        }

        public Type On(in SummonerEnemyLogic.Input.PhysicsProcess input)
        {
            Elapsed += input.Delta;
            return Elapsed >= Get<ISummonerEnemy>().GuardDuration ? To<Summoning>() : ToSelf();
        }
    }

    /// <summary>
    /// 盾を下ろして増援を呼ぶ（無防備）
    /// </summary>
    public record Summoning : Active, IGet<SummonerEnemyLogic.Input.PhysicsProcess>
    {
        /// <summary>
        /// 呼んだ回数（OnEnterで初期化する）
        /// </summary>
        private int _called;

        public Summoning()
        {
            this.OnEnter(() =>
            {
                Elapsed = 0f;
                _called = 0;
                Output(new SummonerEnemyLogic.Output.StanceChanged(false, SummonerEnemyLogic.OPEN_SCALE));
            });
        }

        public Type On(in SummonerEnemyLogic.Input.PhysicsProcess input)
        {
            Elapsed += input.Delta;
            int calls = input.HpRatio < SummonerEnemyLogic.ENRAGE_RATIO ? 3 : 2;
            if (_called < calls && Elapsed >= SummonerEnemyLogic.FIRST_CALL + _called * SummonerEnemyLogic.CALL_INTERVAL)
            {
                Get<IBattleRepo>().RequestReinforcement(SummonerEnemyLogic.Calls[_called % SummonerEnemyLogic.Calls.Length]);
                _called++;
                Output(new SummonerEnemyLogic.Output.Called());
            }
            return Elapsed >= Get<ISummonerEnemy>().SummonDuration ? To<Guarding>() : ToSelf();
        }
    }
}
