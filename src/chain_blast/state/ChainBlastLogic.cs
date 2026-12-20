namespace EternalJourney.ChainBlast.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Enemy.Base;
using Godot;

/// <summary>
/// 敵船の爆発ロジックインターフェース
/// </summary>
public interface IChainBlastLogic : ILogicBlock;

/// <summary>
/// 撃破された敵船の爆発ロジック。爆発の大きさ・威力は敵船ごとの設定に従い、周囲の敵へ被害を広げる
/// </summary>
[Meta]
public partial class ChainBlastLogic : LogicBlock, IChainBlastLogic
{
    public ChainBlastLogic()
    {
        // ステートを事前確保
        Set(new ChainBlastState.Listening());
    }

    /// <summary>
    /// 爆発の縁でのダメージの割合（中心は 100%）
    /// </summary>
    public const float EDGE_RATIO = 0.4f;

    /// <summary>
    /// 爆心からの距離に応じたダメージ（範囲外は 0）
    /// </summary>
    /// <param name="damage">爆心でのダメージ</param>
    /// <param name="radius">爆発半径</param>
    /// <param name="distance">爆心からの距離</param>
    public static float DamageAt(float damage, float radius, float distance)
    {
        if (radius <= 0f || damage <= 0f || distance > radius)
        {
            return 0f;
        }
        float t = Math.Clamp(distance / radius, 0f, 1f);
        return damage * (1f - (1f - EDGE_RATIO) * t);
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 敵船が撃破された
        /// </summary>
        public readonly record struct EnemyDestroyed(IBaseEnemy Enemy);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 爆発（周囲の敵にダメージを与える）
        /// </summary>
        /// <param name="Position">爆心</param>
        /// <param name="Radius">半径</param>
        /// <param name="Damage">爆心でのダメージ</param>
        /// <param name="Source">爆発した敵（自分には当てない）</param>
        public readonly record struct Blast(Vector2 Position, float Radius, float Damage, IBaseEnemy Source);
    }
}

/// <summary>
/// 敵船の爆発状態定義
/// </summary>
[StateDiagram]
public abstract partial record ChainBlastState : LogicBlockState
{
    /// <summary>
    /// 撃破を待つ
    /// </summary>
    public record Listening : ChainBlastState, IGet<ChainBlastLogic.Input.EnemyDestroyed>
    {
        public Listening()
        {
            this.OnEnter(() =>
            {
                Get<IBattleRepo>().EnemyDestroyed += OnEnemyDestroyed;
                Get<IBattleRepo>().EnemyCrashed += OnEnemyDestroyed;
            });
            this.OnExit(() =>
            {
                Get<IBattleRepo>().EnemyCrashed -= OnEnemyDestroyed;
                Get<IBattleRepo>().EnemyDestroyed -= OnEnemyDestroyed;
            });
        }

        private void OnEnemyDestroyed(IBaseEnemy enemy) => Input(new ChainBlastLogic.Input.EnemyDestroyed(enemy));

        public Type On(in ChainBlastLogic.Input.EnemyDestroyed input)
        {
            IBaseEnemy enemy = input.Enemy;
            if (enemy.ExplosionRadius > 0f && enemy.ExplosionDamage > 0f)
            {
                Output(new ChainBlastLogic.Output.Blast(enemy.GlobalPosition, enemy.ExplosionRadius, enemy.ExplosionDamage, enemy));
            }
            return ToSelf();
        }
    }
}
