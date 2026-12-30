namespace EternalJourney.Ship.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Bullet.Base;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Ships;
using EternalJourney.Enemy.Base;
using EternalJourney.Ship;
using Godot;

/// <summary>
/// 船ロジックインターフェース
/// </summary>
public interface IShipLogic : ILogicBlock;

/// <summary>
/// 船ロジック
/// </summary>
[Meta]
public partial class ShipLogic : LogicBlock, IShipLogic
{
    public ShipLogic()
    {
        // ステートを事前確保
        Set(new ShipState.Alive());
        Set(new ShipState.Sinking());
    }


    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 被弾
        /// </summary>
        public readonly record struct Damaged(float Damage);

        /// <summary>
        /// HP回復
        /// </summary>
        public readonly record struct Healed(float Amount);

        /// <summary>
        /// 画面の中央に着いた
        /// </summary>
        public readonly record struct Arrived;

        /// <summary>
        /// HP がなくなった
        /// </summary>
        public readonly record struct HullBroken;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// HP変化
        /// </summary>
        public readonly record struct HpChanged(float CurrentHp, float MaxHp);

        /// <summary>
        /// 撃墜された（火を噴きながら画面の下へ落ちていく）
        /// </summary>
        public readonly record struct Sink;

        /// <summary>
        /// 画面の下から中央へ入ってくる
        /// </summary>
        public readonly record struct Enter;

        /// <summary>
        /// 船の種類に合わせて絵を替える
        /// </summary>
        public readonly record struct SkinChanged(string SpritePath, string GlowPath);

        /// <summary>
        /// 敵の攻撃がシールドに当たった
        /// </summary>
        public readonly record struct ShieldHit(Vector2 Position);

        /// <summary>
        /// バリアの表示を切り替える
        /// </summary>
        public readonly record struct BarrierChanged(bool Active);
    }

}

/// <summary>
/// 状態定義
/// </summary>
[StateDiagram]
public abstract partial record ShipState : LogicBlockState
{
    /// <summary>
    /// 生存状態
    /// </summary>
    public record Alive : ShipState, IGet<ShipLogic.Input.Damaged>, IGet<ShipLogic.Input.Healed>,
        IGet<ShipLogic.Input.Arrived>, IGet<ShipLogic.Input.HullBroken>
    {
        /// <summary>
        /// 研究効果の購読用バインディング
        /// </summary>
        private AutoValue<ResearchBonus>.Binding? _researchBinding;

        /// <summary>
        /// バリアの購読用バインディング
        /// </summary>
        private AutoValue<bool>.Binding? _barrierBinding;

        /// <summary>
        /// 防御の下限（守りを捨てるスキルでも、受けるダメージは2倍まで）
        /// </summary>
        private const float MIN_DEF = -50f;

        /// <summary>
        /// 適用済みの研究による最大HP加算値（OnEnterで初期化する）
        /// </summary>
        private float _appliedMaxHpBonus;

        /// <summary>
        /// 研究による防御加算値（OnEnterで初期化する）
        /// </summary>
        private float _researchDef;

        public Alive()
        {
            this.OnEnter(() =>
            {
                IShip ship = Get<IShip>();
                IBattleRepo battleRepo = Get<IBattleRepo>();
                _appliedMaxHpBonus = 0f;
                _researchDef = 0f;
                ShipDefinition definition = Get<IProgressRepo>().Ship;
                ship.AreaEntered += OnAreaEntered;
                battleRepo.BattleStarted += OnBattleStarted;
                battleRepo.ShipHealRequested += OnHealRequested;
                battleRepo.ShipDamageRequested += OnDamageRequested;
                battleRepo.ShieldStruck += OnShieldStruck;
                _barrierBinding = battleRepo.ShipBarrier.Bind();
                _barrierBinding.OnValue(active => Output(new ShipLogic.Output.BarrierChanged(active)));
                // 購読登録時に現在値が即時通知される
                _researchBinding = battleRepo.Research.Bind();
                _researchBinding.OnValue(OnResearchChanged);
                Output(new ShipLogic.Output.SkinChanged(definition.SpritePath, definition.GlowPath));
            });
            this.OnExit(() =>
            {
                IShip ship = Get<IShip>();
                IBattleRepo battleRepo = Get<IBattleRepo>();
                ship.AreaEntered -= OnAreaEntered;
                battleRepo.BattleStarted -= OnBattleStarted;
                battleRepo.ShipHealRequested -= OnHealRequested;
                battleRepo.ShipDamageRequested -= OnDamageRequested;
                battleRepo.ShieldStruck -= OnShieldStruck;
                _barrierBinding?.Dispose();
                _barrierBinding = null;
                _researchBinding?.Dispose();
                _researchBinding = null;
            });
        }

        /// <summary>
        /// 研究効果の変化：最大HPは前回との差だけ最大値・現在値を変える（もろい船では最初に減る）
        /// </summary>
        private void OnResearchChanged(ResearchBonus bonus)
        {
            _researchDef = bonus.ShipDef;
            float diff = bonus.ShipMaxHp - _appliedMaxHpBonus;
            if (diff == 0f)
            {
                return;
            }
            _appliedMaxHpBonus = bonus.ShipMaxHp;
            IShip ship = Get<IShip>();
            ship.Status.MaxDur += diff;
            ship.Status.CurrentDur = Math.Max(1f, ship.Status.CurrentDur + diff);
            Output(new ShipLogic.Output.HpChanged(ship.Status.CurrentDur, ship.Status.MaxDur));
        }

        private void OnBattleStarted() => Output(new ShipLogic.Output.Enter());

        /// <summary>
        /// 中央に着いた：HPの表示を出し、始まりの演出を進める
        /// </summary>
        public Type On(in ShipLogic.Input.Arrived input)
        {
            IShip ship = Get<IShip>();
            Output(new ShipLogic.Output.HpChanged(ship.Status.CurrentDur, ship.Status.MaxDur));
            Get<IBattleRepo>().NotifyShipArrived();
            return ToSelf();
        }

        public Type On(in ShipLogic.Input.HullBroken input) => To<Sinking>();

        public Type On(in ShipLogic.Input.Damaged input)
        {
            ApplyDamage(input.Damage);
            return ToSelf();
        }

        public Type On(in ShipLogic.Input.Healed input)
        {
            ApplyHeal(input.Amount);
            return ToSelf();
        }

        private void OnAreaEntered(Area2D area)
        {
            IBattleRepo battleRepo = Get<IBattleRepo>();
            // 回避: ときどき弾が当たっても傷つかない
            if (area is IBaseBullet bullet && battleRepo.Roll() >= battleRepo.Research.Value.DodgeChance)
            {
                OnShieldStruck(area.GlobalPosition);
                ApplyDamage(DamageFromEnemy(bullet.Status.Atk));
            }
        }

        private void OnShieldStruck(Vector2 position) => Output(new ShipLogic.Output.ShieldHit(position));

        /// <summary>
        /// ビーム・体当たりなど、弾以外の攻撃
        /// </summary>
        private void OnDamageRequested(float enemyAtk) => ApplyDamage(DamageFromEnemy(enemyAtk));

        /// <summary>
        /// 敵の攻撃力から、デバフ・脅威レベル・船の防御を反映した被ダメージを求める
        /// </summary>
        private float DamageFromEnemy(float enemyAtk)
        {
            IBattleRepo battleRepo = Get<IBattleRepo>();
            IShip ship = Get<IShip>();
            float shipDef = ship.Status.Def + battleRepo.Buff.ShipDef + _researchDef;
            // 時間経過の脅威レベルで敵の攻撃は強くなる
            return enemyAtk * BattleRepo.ENEMY_BASE_ATK_MULTIPLIER * battleRepo.Buff.EnemyAtkMultiplier
                * battleRepo.EnemyThreatAtkMultiplier * (100f / (100f + Math.Max(MIN_DEF, shipDef)));
        }

        private void OnHealRequested(float amount)
        {
            ApplyHeal(amount);
        }

        private void ApplyDamage(float damage)
        {
            IShip ship = Get<IShip>();
            // バリア中と、HP がなくなった後は被弾しない
            if (Get<IBattleRepo>().ShipBarrier.Value || ship.Status.CurrentDur <= 0f)
            {
                return;
            }
            ship.Status.CurrentDur = Math.Max(0f, ship.Status.CurrentDur - damage);
            Output(new ShipLogic.Output.HpChanged(ship.Status.CurrentDur, ship.Status.MaxDur));
            if (ship.Status.CurrentDur <= 0f)
            {
                Input(new ShipLogic.Input.HullBroken());
            }
        }

        private void ApplyHeal(float amount)
        {
            IShip ship = Get<IShip>();
            ship.Status.CurrentDur = Math.Min(ship.Status.MaxDur, ship.Status.CurrentDur + amount);
            Output(new ShipLogic.Output.HpChanged(ship.Status.CurrentDur, ship.Status.MaxDur));
        }
    }

    /// <summary>
    /// 撃墜された（もう被弾も回復もしない。ゲームオーバーは終わりの演出が伝える）
    /// </summary>
    public record Sinking : ShipState
    {
        public Sinking()
        {
            this.OnEnter(() =>
            {
                Output(new ShipLogic.Output.Sink());
                Get<IBattleRepo>().SinkShip();
            });
        }
    }
}
