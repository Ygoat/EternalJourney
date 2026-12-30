namespace EternalJourney.Enemy.Column.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Bullet.Base;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Ship;
using Godot;

/// <summary>
/// 隊列型エネミーロジックインターフェース
/// </summary>
public interface IColumnEnemyLogic : ILogicBlock;

/// <summary>
/// 隊列型エネミーロジック。
/// 隊で船の周りを横向きに旋回しながら通常弾で攻撃し、一定時間ごとに横一列に並んでチャージ → ビームを放つ。
/// 隊の全員が同じ時間割で動くので、同じ時刻に並び・同じ時刻に撃つ
/// </summary>
[Meta]
public partial class ColumnEnemyLogic : LogicBlock, IColumnEnemyLogic
{
    public ColumnEnemyLogic()
    {
        // ステートを事前確保
        Set(new ColumnEnemyState.SpawnWait());
        Set(new ColumnEnemyState.Waiting());
        Set(new ColumnEnemyState.Approaching());
        Set(new ColumnEnemyState.Circling());
        Set(new ColumnEnemyState.Aligning());
        Set(new ColumnEnemyState.Charging());
        Set(new ColumnEnemyState.Beaming());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 出現
        /// </summary>
        public readonly record struct Spawn(Vector2 SpawnGlobalPosition);

        /// <summary>
        /// 被弾
        /// </summary>
        public readonly record struct BulletHit(IBaseBullet BaseBullet);

        /// <summary>
        /// 止まっている間に耐久が尽きた
        /// </summary>
        public readonly record struct Depleted;

        /// <summary>
        /// 物理フレーム
        /// </summary>
        public readonly record struct PhysicsProcess(float Delta);
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 出現位置へ置く
        /// </summary>
        public readonly record struct StartInvade(Vector2 SpawnGlobalPosition, float Angle);

        /// <summary>
        /// 耐久の変化
        /// </summary>
        public readonly record struct CurrentDurChange(float CurrentDur);

        /// <summary>
        /// 移動
        /// </summary>
        public readonly record struct Move(Vector2 PositionDelta);

        /// <summary>
        /// 機体の向き（旋回中は進む向き＝船に対して横向き、それ以外は船の方）
        /// </summary>
        public readonly record struct Face(float Angle);

        /// <summary>
        /// 損傷段階
        /// </summary>
        public readonly record struct DamageStageChanged(EnemyDamageStage Stage);

        /// <summary>
        /// 通常弾の武器の有効・無効
        /// </summary>
        public readonly record struct WeaponEnabled(bool Enabled);

        /// <summary>
        /// チャージの進み具合（0 で非表示）
        /// </summary>
        public readonly record struct Charge(float Ratio);

        /// <summary>
        /// ビームの照射の有無
        /// </summary>
        public readonly record struct Beam(bool Active);

        /// <summary>
        /// 撃破された
        /// </summary>
        public readonly record struct Destroyed;
    }
}

/// <summary>
/// 隊列型エネミーの状態定義
/// </summary>
[StateDiagram]
public abstract partial record ColumnEnemyState : LogicBlockState
{
    /// <summary>
    /// 船の中心
    /// </summary>
    protected Vector2 Center => Get<IShip>().CenterMarker.GlobalPosition;

    /// <summary>
    /// 回る向き（1 / -1）
    /// </summary>
    protected float Direction => Get<IColumnEnemy>().Clockwise ? 1f : -1f;

    /// <summary>
    /// 前の機体との角度の差
    /// </summary>
    protected float GapAngle
    {
        get
        {
            IColumnEnemy enemy = Get<IColumnEnemy>();
            return Mathf.DegToRad(enemy.OrbitAngularSpeed) * enemy.FollowDelay;
        }
    }

    /// <summary>
    /// 出現待ち
    /// </summary>
    public record SpawnWait : ColumnEnemyState, IGet<ColumnEnemyLogic.Input.Spawn>
    {
        public Type On(in ColumnEnemyLogic.Input.Spawn input)
        {
            Vector2 dir = input.SpawnGlobalPosition.DirectionTo(Get<IShip>().AimPointFrom(input.SpawnGlobalPosition));
            Output(new ColumnEnemyLogic.Output.StartInvade(input.SpawnGlobalPosition, dir.Angle()));
            Output(new ColumnEnemyLogic.Output.Beam(false));
            Output(new ColumnEnemyLogic.Output.Charge(0f));
            return To<Waiting>();
        }
    }

    /// <summary>
    /// 生きている間（被弾・撃破）
    /// </summary>
    public abstract record Alive : ColumnEnemyState, IGet<ColumnEnemyLogic.Input.BulletHit>, IGet<ColumnEnemyLogic.Input.Depleted>
    {
        public Type On(in ColumnEnemyLogic.Input.Depleted input) => KillIfDepleted() ?? ToSelf();

        public Type On(in ColumnEnemyLogic.Input.BulletHit input)
        {
            IColumnEnemy enemy = Get<IColumnEnemy>();
            float currentDur = Get<IBattleRepo>().HitEnemy(enemy, input.BaseBullet);
            Output(new ColumnEnemyLogic.Output.CurrentDurChange(currentDur));
            UpdateDamage(currentDur, enemy.Status.MaxDur);
            return currentDur <= 0 ? Kill() : ToSelf();
        }

        /// <summary>
        /// SP・爆発などで耐久が尽きていたら撃破する
        /// </summary>
        protected Type? KillIfDepleted()
        {
            IColumnEnemy enemy = Get<IColumnEnemy>();
            UpdateDamage(enemy.Status.CurrentDur, enemy.Status.MaxDur);
            return enemy.Status.CurrentDur <= 0 ? Kill() : null;
        }

        private Type Kill()
        {
            Output(new ColumnEnemyLogic.Output.Beam(false));
            Output(new ColumnEnemyLogic.Output.Charge(0f));
            Output(new ColumnEnemyLogic.Output.Destroyed());
            IBattleRepo battleRepo = Get<IBattleRepo>();
            IColumnEnemy enemy = Get<IColumnEnemy>();
            battleRepo.ScoreCountUp(enemy.ScoreValue);
            battleRepo.OnEnemyDestroyed(enemy);
            return To<SpawnWait>();
        }

        private void UpdateDamage(float currentDur, float maxDur) =>
            Output(new ColumnEnemyLogic.Output.DamageStageChanged(EnemyDamage.StageOf(currentDur, maxDur)));

        /// <summary>
        /// 船のいちばん近い部位の方を向く
        /// </summary>
        protected void FaceShip()
        {
            Vector2 position = Get<IColumnEnemy>().GlobalPosition;
            Output(new ColumnEnemyLogic.Output.Face(position.AngleToPoint(Get<IShip>().AimPointFrom(position))));
        }
    }

    /// <summary>
    /// 隊の番号ぶん遅れて動き出す（先頭から順に一列で入ってくる）
    /// </summary>
    public record Waiting : Alive, IGet<ColumnEnemyLogic.Input.PhysicsProcess>
    {
        private float _elapsed;

        public Waiting()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                Output(new ColumnEnemyLogic.Output.WeaponEnabled(false));
            });
        }

        public Type On(in ColumnEnemyLogic.Input.PhysicsProcess input)
        {
            Type? killed = KillIfDepleted();
            if (killed != null)
            {
                return killed;
            }
            IColumnEnemy enemy = Get<IColumnEnemy>();
            _elapsed += input.Delta;
            return _elapsed >= enemy.GroupIndex * enemy.FollowDelay ? To<Approaching>() : ToSelf();
        }
    }

    /// <summary>
    /// 旋回の半径まで近づく
    /// </summary>
    public record Approaching : Alive, IGet<ColumnEnemyLogic.Input.PhysicsProcess>
    {
        public Type On(in ColumnEnemyLogic.Input.PhysicsProcess input)
        {
            Type? killed = KillIfDepleted();
            if (killed != null)
            {
                return killed;
            }
            IColumnEnemy enemy = Get<IColumnEnemy>();
            Vector2 position = enemy.GlobalPosition;
            if (position.DistanceTo(Center) <= enemy.OrbitRadius)
            {
                // 最初の旋回は、後ろの機体ほど短くして全員が同時に並べるようにする
                Get<Circling>().Duration = enemy.CircleDuration + (enemy.GroupSize - 1 - enemy.GroupIndex) * enemy.FollowDelay;
                return To<Circling>();
            }
            FaceShip();
            Vector2 toCenter = (Center - position).Normalized();
            Output(new ColumnEnemyLogic.Output.Move(toCenter * enemy.ApproachSpeed * input.Delta));
            return ToSelf();
        }
    }

    /// <summary>
    /// 横向きで船の周りを旋回し、通常弾で攻撃する
    /// </summary>
    public record Circling : Alive, IGet<ColumnEnemyLogic.Input.PhysicsProcess>
    {
        /// <summary>
        /// 旋回する時間（秒）
        /// </summary>
        public float Duration { get; set; }

        private float _angle;

        private float _elapsed;

        public Circling()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                _angle = ColumnMath.AngleOf(Center, Get<IColumnEnemy>().GlobalPosition);
                Output(new ColumnEnemyLogic.Output.WeaponEnabled(true));
            });
        }

        public Type On(in ColumnEnemyLogic.Input.PhysicsProcess input)
        {
            Type? killed = KillIfDepleted();
            if (killed != null)
            {
                return killed;
            }
            IColumnEnemy enemy = Get<IColumnEnemy>();
            _elapsed += input.Delta;
            if (_elapsed >= Duration)
            {
                Get<Aligning>().CenterAngle = ColumnMath.LineCenterAngle(_angle, enemy.GroupIndex, enemy.GroupSize, GapAngle, Direction);
                return To<Aligning>();
            }
            _angle += Direction * Mathf.DegToRad(enemy.OrbitAngularSpeed) * input.Delta;
            Vector2 target = ColumnMath.OrbitPosition(Center, enemy.OrbitRadius, _angle);
            Output(new ColumnEnemyLogic.Output.Move(target - enemy.GlobalPosition));
            // 進む向きに機首を向ける（船から見ると横向き）
            Output(new ColumnEnemyLogic.Output.Face(ColumnMath.Tangent(_angle, Direction).Angle()));
            return ToSelf();
        }
    }

    /// <summary>
    /// 横一列の位置へ移って船の方を向く（全員が同じ時間で並ぶ）
    /// </summary>
    public record Aligning : Alive, IGet<ColumnEnemyLogic.Input.PhysicsProcess>
    {
        /// <summary>
        /// 並ぶ列の中央の角度
        /// </summary>
        public float CenterAngle { get; set; }

        private Vector2 _from;

        private Vector2 _slot;

        private float _elapsed;

        public Aligning()
        {
            this.OnEnter(() =>
            {
                IColumnEnemy enemy = Get<IColumnEnemy>();
                _elapsed = 0f;
                _from = enemy.GlobalPosition;
                _slot = ColumnMath.LineSlot(Center, enemy.LineRadius, CenterAngle, enemy.GroupIndex, enemy.GroupSize, enemy.LineSpacing, Direction);
                Output(new ColumnEnemyLogic.Output.WeaponEnabled(false));
            });
        }

        public Type On(in ColumnEnemyLogic.Input.PhysicsProcess input)
        {
            Type? killed = KillIfDepleted();
            if (killed != null)
            {
                return killed;
            }
            IColumnEnemy enemy = Get<IColumnEnemy>();
            _elapsed += input.Delta;
            float t = Mathf.Clamp(_elapsed / enemy.AlignDuration, 0f, 1f);
            Vector2 target = _from.Lerp(_slot, 1f - Mathf.Pow(1f - t, 3f));
            Output(new ColumnEnemyLogic.Output.Move(target - enemy.GlobalPosition));
            FaceShip();
            return t >= 1f ? To<Charging>() : ToSelf();
        }
    }

    /// <summary>
    /// ビームのチャージ（止まって光を溜める）
    /// </summary>
    public record Charging : Alive, IGet<ColumnEnemyLogic.Input.PhysicsProcess>
    {
        private float _elapsed;

        public Charging()
        {
            this.OnEnter(() => _elapsed = 0f);
            this.OnExit(() => Output(new ColumnEnemyLogic.Output.Charge(0f)));
        }

        public Type On(in ColumnEnemyLogic.Input.PhysicsProcess input)
        {
            Type? killed = KillIfDepleted();
            if (killed != null)
            {
                return killed;
            }
            IColumnEnemy enemy = Get<IColumnEnemy>();
            _elapsed += input.Delta;
            FaceShip();
            Output(new ColumnEnemyLogic.Output.Charge(Mathf.Clamp(_elapsed / enemy.ChargeDuration, 0.01f, 1f)));
            return _elapsed >= enemy.ChargeDuration ? To<Beaming>() : ToSelf();
        }
    }

    /// <summary>
    /// ビームを放つ（照射中は船に継続ダメージ）
    /// </summary>
    public record Beaming : Alive, IGet<ColumnEnemyLogic.Input.PhysicsProcess>
    {
        private float _elapsed;

        public Beaming()
        {
            this.OnEnter(() =>
            {
                _elapsed = 0f;
                Output(new ColumnEnemyLogic.Output.Beam(true));
            });
            this.OnExit(() => Output(new ColumnEnemyLogic.Output.Beam(false)));
        }

        public Type On(in ColumnEnemyLogic.Input.PhysicsProcess input)
        {
            Type? killed = KillIfDepleted();
            if (killed != null)
            {
                return killed;
            }
            IColumnEnemy enemy = Get<IColumnEnemy>();
            _elapsed += input.Delta;
            FaceShip();
            // ハッキング中はビームを船に当てない
            if (!enemy.IsHacked)
            {
                IBattleRepo battleRepo = Get<IBattleRepo>();
                battleRepo.RequestShipDamage(enemy.BeamAtk * input.Delta);
                IShip ship = Get<IShip>();
                battleRepo.NotifyShieldStruck(ship.Hull.EntryPoint(enemy.GlobalPosition, ship.AimPointFrom(enemy.GlobalPosition)));
            }
            if (_elapsed < enemy.BeamDuration)
            {
                return ToSelf();
            }
            // 撃ち終えたらまた旋回に戻る（全員同じ時間）
            Get<Circling>().Duration = enemy.CircleDuration;
            return To<Circling>();
        }
    }
}
