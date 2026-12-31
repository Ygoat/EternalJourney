namespace EternalJourney.Bullet.Standard.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Bullet.Base;
using EternalJourney.Bullet.Strategies.Collision;
using EternalJourney.Bullet.Strategies.Movement;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using Godot;

/// <summary>
/// 弾丸ロジックインターフェース
/// </summary>
public interface IBulletLogic : ILogicBlock;

/// <summary>
/// 統一弾丸ロジック（移動・衝突をストラテジーに委譲）
/// </summary>
[Meta]
public partial class BulletLogic : LogicBlock, IBulletLogic
{
    public BulletLogic()
    {
        // ステートを事前確保
        Set(new BulletState.EmitWait());
        Set(new BulletState.InFlight());
        Set(new BulletState.Blast());
    }


    /// <summary>
    /// 画面の外へどれだけ離れたら片付けるか（px）。画面外から撃つ敵の弾が、画面に入る前に消えない大きさにする
    /// </summary>
    public const float OUT_OF_AREA_MARGIN = 300f;

    /// <summary>
    /// 画面から十分に離れたか。
    /// 画面に一度も映らなかった弾には「画面から出た」通知が来ないため、座標でも判定する
    /// </summary>
    public static bool IsOutOfArea(Rect2 playArea, Vector2 position) =>
        !playArea.Grow(OUT_OF_AREA_MARGIN).HasPoint(position);

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 射撃
        /// </summary>
        public readonly record struct Emit(Vector2 ShotGlobalPosition, float ShotGlobalAngle);

        /// <summary>
        /// ヒット
        /// </summary>
        public readonly record struct EnemyHit(IBaseEnemy BaseEnemy);

        /// <summary>
        /// ミス
        /// </summary>
        public readonly record struct Miss;

        /// <summary>
        /// 物理処理
        /// </summary>
        public readonly record struct PhysicsProcess(BulletMotion Motion, IBulletMovementStrategy MovementStrategy, Rect2 PlayArea);

        /// <summary>
        /// 爆風タイムアウト
        /// </summary>
        public readonly record struct BlastTimerTimeout();

        /// <summary>
        /// ターゲットヒット（Enemy以外：Shipなど）
        /// </summary>
        public readonly record struct TargetHit();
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
        /// 崩壊
        /// </summary>
        public readonly record struct Collapse;

        /// <summary>
        /// 移動
        /// </summary>
        /// <param name="NextPositionDelta">移動差分</param>
        /// <param name="Direction">次の進む向き</param>
        public readonly record struct Move(Vector2 NextPositionDelta, Vector2 Direction);

        /// <summary>
        /// 当たった敵から近くの敵へ、稲妻が飛び移る
        /// </summary>
        /// <param name="From">当たった敵</param>
        /// <param name="Count">飛び移る数</param>
        /// <param name="Range">飛び移る距離（px）</param>
        /// <param name="Damage">威力</param>
        /// <param name="Weapon">撃った武器</param>
        public readonly record struct Chain(IBaseEnemy From, int Count, float Range, float Damage, WeaponSource? Weapon);

        /// <summary>
        /// 当たった敵の次に近い敵へ跳ね返る
        /// </summary>
        /// <param name="From">当たった敵</param>
        /// <param name="Range">跳ね返る距離（px）</param>
        public readonly record struct Ricochet(IBaseEnemy From, float Range);

        /// <summary>
        /// 飛ぶほど育つ（研究の「成長弾」）
        /// </summary>
        /// <param name="Damage">撃ったときに対する威力の倍率</param>
        /// <param name="Size">撃ったときに対する大きさの倍率</param>
        public readonly record struct Grown(float Damage, float Size);

        /// <summary>
        /// 当たった場所から、同じ弾が別の方向へもう1発生まれる（研究の「分身弾」）
        /// </summary>
        /// <param name="From">当たった敵（分身は当たらない）</param>
        /// <param name="Angle">飛んでいく向き（ラジアン）</param>
        /// <param name="Rate">元の弾に対する威力の割合</param>
        public readonly record struct Clone(IBaseEnemy From, float Angle, float Rate);

        /// <summary>
        /// 自ノード除去
        /// </summary>
        public readonly record struct RemoveSelf();

        /// <summary>
        /// 今回の飛翔の速さ（バフ乗数適用後の値。元の Status.Spd は変えない）
        /// </summary>
        public readonly record struct SpdUpdated(float Spd);
    }

}

/// <summary>
/// 状態定義
/// </summary>
[StateDiagram]
public abstract partial record BulletState : LogicBlockState
{
    /// <summary>
    /// 今回撃った弾の威力（チャージや強化の倍率込み）
    /// </summary>
    private static float Power(IBaseBullet bullet) => bullet.Status.Atk * bullet.DamageMultiplier;

    /// <summary>
    /// 射出待機
    /// </summary>
    public record EmitWait : BulletState, IGet<BulletLogic.Input.Emit>
    {
        public EmitWait()
        {
        }

        public Type On(in BulletLogic.Input.Emit input)
        {
            // 弾速アップは味方の弾だけに掛ける（敵も同じ弾のシーンを使うため、陣営で分ける）
            IBattleRepo battleRepo = Get<IBattleRepo>();
            IBaseBullet baseBullet = Get<IBaseBullet>();
            float spd = baseBullet.Status.Spd * (baseBullet.IsPlayerOwned ? 1f + battleRepo.Buff.BulletSpeed : 1f);
            Output(new BulletLogic.Output.SpdUpdated(spd));

            // プレイヤーの弾は研究の貫通強化だけ耐久（＝貫通できる回数）を増やす
            if (baseBullet.IsPlayerOwned)
            {
                int pierce = battleRepo.Research.Value.PierceBonus;
                if (pierce > 0)
                {
                    Output(new BulletLogic.Output.CurrentDurChange(baseBullet.Status.CurrentDur + pierce));
                }
            }

            // 事前確保済みのInFlightステートに発射情報を設定してから遷移
            InFlight inFlight = Get<InFlight>();
            inFlight.ShotGlobalPosition = input.ShotGlobalPosition;
            inFlight.ShotGlobalAngle = input.ShotGlobalAngle;
            return To<InFlight>();
        }
    }

    /// <summary>
    /// 飛翔
    /// </summary>
    public record InFlight : BulletState, IGet<BulletLogic.Input.PhysicsProcess>, IGet<BulletLogic.Input.EnemyHit>, IGet<BulletLogic.Input.TargetHit>, IGet<BulletLogic.Input.Miss>
    {
        public Vector2 ShotGlobalPosition { get; set; }
        public float ShotGlobalAngle { get; set; }

        /// <summary>
        /// 次に周りを焼く時刻（撃ってからの秒数。OnEnterで初期化する）
        /// </summary>
        private float _nextPulse;

        /// <summary>
        /// 飛んだ道のり（px。OnEnterで初期化する）
        /// </summary>
        private float _travelled;

        /// <summary>
        /// 「成長弾」が育ちきるまでの道のり（px）
        /// </summary>
        private const float GROWTH_DISTANCE = 420f;

        /// <summary>
        /// 「成長弾」の大きさの、威力の増加率に対する割合と、その上限
        /// </summary>
        private const float GROWTH_SIZE_RATE = 0.9f;

        private const float MAX_GROWTH_SIZE = 1.2f;

        /// <summary>
        /// 「分身弾」が、元の弾の向きからそれる角度の範囲（度）
        /// </summary>
        private const float MIN_CLONE_ANGLE = 45f;

        private const float MAX_CLONE_ANGLE = 150f;

        public InFlight()
        {
            this.OnEnter(() =>
            {
                _nextPulse = Get<IBaseBullet>().Perks.PulseInterval;
                _travelled = 0f;
            });
        }

        public Type On(in BulletLogic.Input.PhysicsProcess input)
        {
            // 移動ストラテジーに移動計算を委譲
            IBaseBullet baseBullet = Get<IBaseBullet>();
            IBattleRepo battleRepo = Get<IBattleRepo>();
            // 「鈍化」は敵の弾だけに効く
            BulletMotion motion = baseBullet.IsPlayerOwned
                ? input.Motion
                : input.Motion with { Speed = input.Motion.Speed * battleRepo.SlowScaleAt(input.Motion.Position) };
            BulletStep step = input.MovementStrategy.Move(motion);
            Output(new BulletLogic.Output.Move(step.Delta, step.Direction));
            if (step.Finished || BulletLogic.IsOutOfArea(input.PlayArea, input.Motion.Position))
            {
                Output(new BulletLogic.Output.RemoveSelf());
                return To<EmitWait>();
            }
            Grow(baseBullet, battleRepo.Research.Value.ShotGrowthRate, step.Delta.Length());
            BulletPerks perks = baseBullet.Perks;
            if (perks.PulseInterval > 0f && input.Motion.ElapsedTime >= _nextPulse)
            {
                _nextPulse += perks.PulseInterval;
                battleRepo.RequestBlast(new BlastRequest(
                    input.Motion.Position, perks.PulseRadius, Power(baseBullet) * perks.PulseDamageRate, Source: baseBullet.Source));
            }
            // 飛んでいられる時間が過ぎたら尽きる（爆発弾はその場で爆発する）
            bool expired = perks.LifeSeconds > 0f && input.Motion.ElapsedTime >= perks.LifeSeconds;
            return CheckUnderZeroDurability(expired ? 0f : baseBullet.Status.CurrentDur);
        }

        /// <summary>
        /// 「成長弾」: 飛んだ道のりに応じて、味方の弾を強く大きくする
        /// </summary>
        private void Grow(IBaseBullet bullet, float rate, float distance)
        {
            if (!bullet.IsPlayerOwned || rate <= 0f || _travelled >= GROWTH_DISTANCE)
            {
                return;
            }
            _travelled += distance;
            float grown = rate * Math.Min(1f, _travelled / GROWTH_DISTANCE);
            Output(new BulletLogic.Output.Grown(1f + grown, 1f + Math.Min(MAX_GROWTH_SIZE, grown * GROWTH_SIZE_RATE)));
        }

        public Type On(in BulletLogic.Input.EnemyHit input)
        {
            // 衝突ストラテジーから耐久コストを取得
            IBattleRepo battleRepo = Get<IBattleRepo>();
            IBaseBullet baseBullet = Get<IBaseBullet>();
            IBulletCollisionStrategy collisionStrategy = baseBullet.CollisionStrategy;

            float durabilityCost = collisionStrategy.GetDurabilityCost();
            float currentDur = battleRepo.ReduceBulletDurability(baseBullet.Status.CurrentDur, durabilityCost);

            // 耐久値変更を通知
            Output(new BulletLogic.Output.CurrentDurChange(currentDur));
            ApplyHitPerks(input.BaseEnemy, baseBullet, currentDur);
            // 耐久値チェック
            return CheckUnderZeroDurability(currentDur);
        }

        /// <summary>
        /// 命中したときの特別な働き（吸収・稲妻・跳ね返り。味方の弾だけ）
        /// </summary>
        private void ApplyHitPerks(IBaseEnemy enemy, IBaseBullet bullet, float currentDur)
        {
            if (!bullet.IsPlayerOwned)
            {
                return;
            }
            IBattleRepo battleRepo = Get<IBattleRepo>();
            BulletPerks perks = bullet.Perks;
            if (perks.LeechHeal > 0f)
            {
                battleRepo.RequestShipRepair(perks.LeechHeal);
            }
            if (perks.ChainCount > 0)
            {
                Output(new BulletLogic.Output.Chain(enemy, perks.ChainCount, perks.ChainRange, Power(bullet) * perks.ChainDamageRate, bullet.Source));
            }
            // 進化「連鎖電撃」: 弾が当たると、ときどき稲妻が走る（爆発弾は対象外）
            else if (bullet.CollisionStrategy.DamageKind == DamageKind.Bullet
                && battleRepo.Research.Value.StepOf(Evolution.ChainLightning) is { Amount: > 0 } step
                && battleRepo.Roll() < step.Chance)
            {
                Output(new BulletLogic.Output.Chain(
                    enemy, step.Amount, EvolutionCatalog.CHAIN_RANGE, Power(bullet) * step.Rate, bullet.Source?.Scaled(step.Rate)));
            }
            if (perks.RicochetRange > 0f && currentDur > 0f)
            {
                Output(new BulletLogic.Output.Ricochet(enemy, perks.RicochetRange));
            }
            float cloneRate = battleRepo.Research.Value.ShotCloneRate;
            if (cloneRate > 0f && !bullet.IsClone)
            {
                // 0〜1 の乱数の前半を左、後半を右に使う
                float roll = ((float)battleRepo.Roll() * 2f) - 1f;
                float turn = Mathf.DegToRad(Mathf.Lerp(MIN_CLONE_ANGLE, MAX_CLONE_ANGLE, Math.Abs(roll)));
                Output(new BulletLogic.Output.Clone(enemy, bullet.Rotation + (roll < 0f ? -turn : turn), cloneRate));
            }
        }

        public Type On(in BulletLogic.Input.TargetHit input)
        {
            // 船は貫通させない。貫通弾でも残りの耐久を使い切り、その場で消える（爆発弾は爆発する）
            Output(new BulletLogic.Output.CurrentDurChange(0f));
            return CheckUnderZeroDurability(0f);
        }

        public Type On(in BulletLogic.Input.Miss input)
        {
            // 崩壊を出力して射出待機に遷移
            Output(new BulletLogic.Output.RemoveSelf());
            return To<EmitWait>();
        }

        private Type CheckUnderZeroDurability(float currentDur)
        {
            if (currentDur <= 0)
            {
                // 衝突ストラテジーに基づいて分岐
                IBulletCollisionStrategy collisionStrategy = Get<IBaseBullet>().CollisionStrategy;
                OnDepletedAction action = collisionStrategy.GetOnDepletedAction();

                Output(new BulletLogic.Output.Collapse());
                switch (action)
                {
                    case OnDepletedAction.Blast:
                        return To<Blast>();
                    default:
                        Output(new BulletLogic.Output.RemoveSelf());
                        return To<EmitWait>();
                }
            }
            return ToSelf();
        }
    }

    /// <summary>
    /// 爆風（衝突ストラテジーがBlastを返した場合のみ遷移）
    /// </summary>
    public record Blast : BulletState, IGet<BulletLogic.Input.BlastTimerTimeout>, IGet<BulletLogic.Input.EnemyHit>, IGet<BulletLogic.Input.TargetHit>
    {
        public Blast()
        {
            this.OnEnter(() =>
            {
                IBaseBullet bullet = Get<IBaseBullet>();
                if (!bullet.IsPlayerOwned)
                {
                    return;
                }
                // クラスター弾: もともと小さな爆発が広がる
                BulletPerks perks = bullet.Perks;
                RequestRing(bullet, perks.ClusterCount, perks.ClusterDistance, perks.ClusterRadius, perks.ClusterDamageRate);
                // 進化「分裂爆発」
                EvolutionStep split = Get<IBattleRepo>().Research.Value.StepOf(Evolution.SplitBlast);
                RequestRing(bullet, split.Amount, EvolutionCatalog.SPLIT_DISTANCE, EvolutionCatalog.SPLIT_RADIUS, split.Rate);
            });
        }

        /// <summary>
        /// 破裂した場所のまわりに小さな爆発を起こす
        /// </summary>
        private void RequestRing(IBaseBullet bullet, int count, float distance, float radius, float damageRate)
        {
            for (int i = 0; i < count; i++)
            {
                // 弾の向きに対して斜めに広げ、進む先と左右をまんべんなく覆う
                float angle = bullet.Rotation + ((i + 0.5f) * Mathf.Tau / count);
                Get<IBattleRepo>().RequestBlast(new BlastRequest(
                    bullet.GlobalPosition + (Vector2.FromAngle(angle) * distance), radius, Power(bullet) * damageRate,
                    Source: bullet.Source?.Scaled(damageRate)));
            }
        }

        public Type On(in BulletLogic.Input.BlastTimerTimeout input)
        {
            // 自ノード除去を出力
            Output(new BulletLogic.Output.RemoveSelf());
            // 射出待機に遷移
            return To<EmitWait>();
        }

        public Type On(in BulletLogic.Input.EnemyHit input) => ToSelf();

        public Type On(in BulletLogic.Input.TargetHit input)
        {
            return ToSelf();
        }
    }
}
