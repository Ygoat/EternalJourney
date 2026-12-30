namespace EternalJourney.ChainBlast.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Weapon;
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

        /// <summary>
        /// 敵の撃破によらない爆発を要求された
        /// </summary>
        public readonly record struct BlastRequested(BlastRequest Request);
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
        /// <param name="Kind">ダメージの種類（敵の爆発か、爆発弾によるものか）</param>
        /// <param name="Source">爆発した敵（自分には当てない。敵の撃破によらない爆発なら null）</param>
        /// <param name="SpreadsPoison">範囲の敵に毒を与えるか（進化「毒の連鎖」）</param>
        /// <param name="Weapon">起こした武器（敵の爆発や SP は null）</param>
        public readonly record struct Blast(Vector2 Position, float Radius, float Damage, DamageKind Kind, IBaseEnemy? Source, bool SpreadsPoison = false, WeaponType? Weapon = null);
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
    public record Listening : ChainBlastState, IGet<ChainBlastLogic.Input.EnemyDestroyed>, IGet<ChainBlastLogic.Input.BlastRequested>
    {
        public Listening()
        {
            this.OnEnter(() =>
            {
                Get<IBattleRepo>().EnemyDestroyed += OnEnemyDestroyed;
                Get<IBattleRepo>().EnemyCrashed += OnEnemyDestroyed;
                Get<IBattleRepo>().BlastRequested += OnBlastRequested;
            });
            this.OnExit(() =>
            {
                Get<IBattleRepo>().BlastRequested -= OnBlastRequested;
                Get<IBattleRepo>().EnemyCrashed -= OnEnemyDestroyed;
                Get<IBattleRepo>().EnemyDestroyed -= OnEnemyDestroyed;
            });
        }

        private void OnEnemyDestroyed(IBaseEnemy enemy) => Input(new ChainBlastLogic.Input.EnemyDestroyed(enemy));

        private void OnBlastRequested(BlastRequest request) => Input(new ChainBlastLogic.Input.BlastRequested(request));

        public Type On(in ChainBlastLogic.Input.BlastRequested input)
        {
            BlastRequest request = input.Request;
            Output(new ChainBlastLogic.Output.Blast(request.Position, request.Radius, request.Damage, request.Kind, request.Source, Weapon: request.Weapon));
            return ToSelf();
        }

        public Type On(in ChainBlastLogic.Input.EnemyDestroyed input)
        {
            IBaseEnemy enemy = input.Enemy;
            ResearchBonus research = Get<IBattleRepo>().Research.Value;
            if (enemy.ExplosionRadius > 0f && enemy.ExplosionDamage > 0f)
            {
                float radius = WeaponSynergy.BlastRadius(enemy.ExplosionRadius, enemy.IsPoisoned);
                Output(new ChainBlastLogic.Output.Blast(
                    enemy.GlobalPosition, radius, enemy.ExplosionDamage * (1f + research.ChainBlastRate), DamageKind.ChainBlast, enemy));
            }
            // 進化「毒の連鎖」: 毒を受けた敵が倒れると、まわりの敵へ毒が広がる
            if (enemy.IsPoisoned && research.Has(Evolution.Plague))
            {
                Output(new ChainBlastLogic.Output.Blast(
                    enemy.GlobalPosition, EvolutionCatalog.PLAGUE_RADIUS, 0f, DamageKind.Poison, enemy, SpreadsPoison: true));
            }
            return ToSelf();
        }
    }
}
