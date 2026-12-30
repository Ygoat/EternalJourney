namespace EternalJourney.Enemy.Standard.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Bullet.Base;
using EternalJourney.Enemy.Standard;
using EternalJourney.Enemy.Strategies.Movement;
using EternalJourney.Ship;
using Godot;



/// <summary>
/// エネミーロジックインターフェース
/// </summary>
public interface IStandardEnemyLogic : ILogicBlock;

/// <summary>
/// エネミーロジック
/// </summary>
[Meta]
public partial class StandardEnemyLogic : LogicBlock, IStandardEnemyLogic
{
    public StandardEnemyLogic()
    {
        // ステートを事前確保
        Set(new StandardEnemyState.SpawnWait());
        Set(new StandardEnemyState.Invading());
    }

    /// <summary>
    /// 画面の外へどれだけ離れたら片付けるか（px）。出現位置（画面外 110px 程度）や隊形のずれより大きくする
    /// </summary>
    public const float OUT_OF_AREA_MARGIN = 200f;

    /// <summary>
    /// 画面から十分に離れたか。描画の揺れに左右されないよう、画面の矩形と座標だけで判定する
    /// </summary>
    /// <param name="playArea">画面の矩形</param>
    /// <param name="position">敵の位置</param>
    public static bool IsOutOfArea(Rect2 playArea, Vector2 position) =>
        !playArea.Grow(OUT_OF_AREA_MARGIN).HasPoint(position);

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// スポーン
        /// </summary>
        public readonly record struct Spawn(Vector2 SpawnGlobalPosition, float SpawnGlobalAngle);

        /// <summary>
        /// ターゲット検知
        /// </summary>
        public readonly record struct Detect;

        /// <summary>
        /// ヒット
        /// </summary>
        public readonly record struct BulletHit(IBaseBullet BaseBullet);

        /// <summary>
        /// 止まっている間に耐久が尽きた
        /// </summary>
        public readonly record struct Depleted;

        /// <summary>
        /// 物理処理
        /// </summary>
        /// <param name="Direction">方向</param>
        /// <param name="Speed">速度</param>
        /// <param name="ElapsedTime">経過時間</param>
        /// <param name="MovementStrategy">移動戦略</param>
        /// <param name="CurrentPosition">現在位置</param>
        /// <param name="PlayArea">画面の矩形（ここから大きく離れたら片付ける）</param>
        public readonly record struct PhysicsProcess(
            Vector2 Direction,
            float Speed,
            float ElapsedTime,
            IMovementStrategy MovementStrategy,
            Vector2 CurrentPosition,
            Rect2 PlayArea);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 耐久値変化
        /// </summary>
        public readonly record struct CurrentDurChange(float CurrentDur);

        /// <summary>
        /// 侵攻開始
        /// </summary>
        /// <param name="SpawnGlobalPosition"></param>
        /// <param name="SpawnGlobalAngle"></param>
        public readonly record struct StartInvade(Vector2 SpawnGlobalPosition, float SpawnGlobalAngle);

        /// <summary>
        /// 破壊
        /// </summary>
        public readonly record struct Destroyed;

        /// <summary>
        /// 移動
        /// </summary>
        /// <param name="NextPositionDelta"></param>
        public readonly record struct Move(Vector2 NextPositionDelta);

        /// <summary>
        /// カラー更新
        /// </summary>
        public readonly record struct DamageStageChanged(EnemyDamageStage Stage);

    }

}

/// <summary>
/// 状態定義
/// </summary>
[StateDiagram]
public abstract partial record StandardEnemyState : LogicBlockState
{
    /// <summary>
    /// スポーン待機
    /// </summary>
    public record SpawnWait : StandardEnemyState, IGet<StandardEnemyLogic.Input.Spawn>
    {
        public SpawnWait()
        {
        }

        public Type On(in StandardEnemyLogic.Input.Spawn input)
        {
            IShip ship = Get<IShip>();
            Vector2 dir = input.SpawnGlobalPosition.DirectionTo(ship.AimPointFrom(input.SpawnGlobalPosition));
            Output(new StandardEnemyLogic.Output.StartInvade(input.SpawnGlobalPosition, dir.Angle()));
            return To<Invading>();
        }
    }

    /// <summary>
    /// 侵攻
    /// </summary>
    public record Invading : StandardEnemyState, IGet<StandardEnemyLogic.Input.PhysicsProcess>, IGet<StandardEnemyLogic.Input.BulletHit>, IGet<StandardEnemyLogic.Input.Depleted>
    {
        /// <summary>
        /// 最後にボスの耐久として通知した値（変わったときだけ通知する。OnEnterで初期化する）
        /// </summary>
        private float _reportedBossHp = -1f;

        public Invading()
        {
            this.OnEnter(() => _reportedBossHp = -1f);
        }

        public Type On(in StandardEnemyLogic.Input.PhysicsProcess input)
        {
            // 移動戦略を使用して位置を更新
            Vector2 nextPositionDelta = input.MovementStrategy.CalculateMovement(
                input.CurrentPosition,
                input.Direction,
                input.Speed,
                input.ElapsedTime);
            IStandardEnemy standardEnemy = Get<IStandardEnemy>();
            ShipHull hull = Get<IShip>().Hull;
            // 突撃型だけは船体に当たりにいく。ほかの敵は船体をよける（ハッキング中の突撃型も体当たりしないのでよける）
            bool rams = standardEnemy.RamAtk > 0f && !standardEnemy.IsHacked;
            if (!rams)
            {
                nextPositionDelta = standardEnemy.IsBoss || standardEnemy.GrabsHull
                    ? HullAvoidance.Block(hull, input.CurrentPosition, nextPositionDelta, standardEnemy.BodyRadius)
                    : HullAvoidance.Steer(hull, input.CurrentPosition, nextPositionDelta, standardEnemy.BodyRadius);
            }
            Output(new StandardEnemyLogic.Output.Move(nextPositionDelta));
            UpdateDamage(standardEnemy.Status.CurrentDur, standardEnemy.Status.MaxDur);
            Type destroyed = CheckUnderZeroDurability(standardEnemy.Status.CurrentDur);
            if (destroyed != typeof(Invading))
            {
                return destroyed;
            }
            // 突撃型: 船に届いたら体当たりして自爆する（撃破扱いにはしない）
            if (rams && hull.Distance(standardEnemy.GlobalPosition) <= standardEnemy.RamDistance)
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                battleRepo.RequestShipDamage(standardEnemy.RamAtk);
                battleRepo.NotifyEnemyCrashed(standardEnemy);
                Output(new StandardEnemyLogic.Output.Destroyed());
                return To<SpawnWait>();
            }
            // 画面から大きく離れたら片付ける（撃破扱いにはしない）
            if (StandardEnemyLogic.IsOutOfArea(input.PlayArea, input.CurrentPosition))
            {
                Output(new StandardEnemyLogic.Output.Destroyed());
                return To<SpawnWait>();
            }
            return ToSelf();
        }

        public Type On(in StandardEnemyLogic.Input.BulletHit input)
        {
            IBattleRepo battleRepo = Get<IBattleRepo>();
            IStandardEnemy standardEnemy = Get<IStandardEnemy>();
            float currentDur = battleRepo.HitEnemy(standardEnemy, input.BaseBullet);
            Output(new StandardEnemyLogic.Output.CurrentDurChange(currentDur));
            UpdateDamage(currentDur, standardEnemy.Status.MaxDur);
            return CheckUnderZeroDurability(currentDur);
        }

        public Type On(in StandardEnemyLogic.Input.Depleted input)
        {
            IStandardEnemy standardEnemy = Get<IStandardEnemy>();
            UpdateDamage(standardEnemy.Status.CurrentDur, standardEnemy.Status.MaxDur);
            return CheckUnderZeroDurability(standardEnemy.Status.CurrentDur);
        }

        private Type CheckUnderZeroDurability(float currentDur)
        {
            // 耐久値が0以下の場合
            if (currentDur <= 0)
            {
                // 破壊を出力する
                Output(new StandardEnemyLogic.Output.Destroyed());

                // スコアをカウントアップさせる（JSONの設定値を使用）
                IBattleRepo battleRepo = Get<IBattleRepo>();
                IStandardEnemy standardEnemy = Get<IStandardEnemy>();
                battleRepo.ScoreCountUp(standardEnemy.ScoreValue);
                battleRepo.OnEnemyDestroyed(standardEnemy);

                // スポーン待機に遷移する
                return To<SpawnWait>();
            }
            return ToSelf();
        }

        private void UpdateDamage(float currentDur, float maxDur)
        {
            // 耐久に応じた損傷段階（ヒビ・黒煙）を表示に伝える
            Output(new StandardEnemyLogic.Output.DamageStageChanged(EnemyDamage.StageOf(currentDur, maxDur)));
            // ボスなら耐久ゲージ用に通知する（SP によるダメージもここで拾う）
            IStandardEnemy enemy = Get<IStandardEnemy>();
            if (!enemy.IsBoss)
            {
                return;
            }
            // 倒れたら、部位が残っていてもゲージは空にする
            float hp = currentDur <= 0f ? 0f : currentDur + enemy.PartsDur;
            if (!Mathf.IsEqualApprox(hp, _reportedBossHp))
            {
                _reportedBossHp = hp;
                Get<IBattleRepo>().NotifyBossHpChanged(hp, maxDur + enemy.PartsMaxDur);
            }
        }
    }
}
