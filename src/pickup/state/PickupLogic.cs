namespace EternalJourney.Pickup.State;

using System;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Ship;
using Godot;

/// <summary>
/// 回収物ロジックインターフェース
/// </summary>
public interface IPickupLogic : ILogicBlock;

/// <summary>
/// 回収物ロジック
/// </summary>
[Meta]
public partial class PickupLogic : LogicBlock, IPickupLogic
{
    public PickupLogic()
    {
        Set(new PickupState.Contents());
        // ステートを事前確保
        Set(new PickupState.Idle());
        Set(new PickupState.Scattering());
        Set(new PickupState.Bouncing());
        Set(new PickupState.Drifting());
        Set(new PickupState.Attracted());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// ドロップ（撃破位置に出現する）
        /// </summary>
        /// <param name="GlobalPosition">撃破位置</param>
        /// <param name="Piece">中身の量と見た目</param>
        /// <param name="Scatter">散らばる向きと強さ（各軸 -1〜1）</param>
        /// <param name="PlayArea">画面の矩形</param>
        /// <param name="Hull">船体の輪郭</param>
        public readonly record struct Drop(
            Vector2 GlobalPosition, LootPiece Piece, Vector2 Scatter, Rect2 PlayArea, ShipHull Hull);

        /// <summary>
        /// 物理処理
        /// </summary>
        public readonly record struct PhysicsProcess(double Delta);

        /// <summary>
        /// 磁気パルスに触れた
        /// </summary>
        public readonly record struct PulseTouched;

        /// <summary>
        /// Shipに触れた
        /// </summary>
        public readonly record struct ShipTouched;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 出現（位置・大きさ・上へ跳ね飛ぶか）
        /// </summary>
        public readonly record struct Appeared(Vector2 GlobalPosition, PickupSize Size, bool Bounced);

        /// <summary>
        /// 移動
        /// </summary>
        public readonly record struct Move(Vector2 PositionDelta);

        /// <summary>
        /// 磁気パルスに捕まり、船へ引かれている（尾の演出用）
        /// </summary>
        /// <param name="Velocity">引かれる向きと速さ（px/秒）</param>
        public readonly record struct Pulled(Vector2 Velocity);

        /// <summary>
        /// 船に回収された（きらめきの演出用）
        /// </summary>
        public readonly record struct Collected;

        /// <summary>
        /// 除去（プールへ返却する）
        /// </summary>
        public readonly record struct RemoveSelf;
    }
}

/// <summary>
/// 回収物の状態定義
/// </summary>
[StateDiagram]
public abstract partial record PickupState : LogicBlockState
{
    /// <summary>
    /// 中身（ドロップのたびに入れ替わる）
    /// </summary>
    public sealed class Contents
    {
        public float Amount { get; set; }
    }

    /// <summary>
    /// 待機（プール内、またはドロップ待ち）
    /// </summary>
    public record Idle : PickupState, IGet<PickupLogic.Input.Drop>
    {
        public Type On(in PickupLogic.Input.Drop input)
        {
            Get<Contents>().Amount = input.Piece.Amount;
            PickupFlight flight = PickupFlight.Plan(input.GlobalPosition, input.PlayArea, input.Scatter, input.Hull);
            Output(new PickupLogic.Output.Appeared(input.GlobalPosition, input.Piece.Size, flight.Bounced));
            if (flight.Bounced)
            {
                Get<Bouncing>().Flight = flight;
                return To<Bouncing>();
            }
            Get<Scattering>().Flight = flight;
            return To<Scattering>();
        }
    }

    /// <summary>
    /// 倒した位置から飛んでいる。着いたら下に流れ始める
    /// </summary>
    public abstract record Flying : PickupState, IGet<PickupLogic.Input.PhysicsProcess>
    {
        /// <summary>
        /// 飛び方（遷移の前に設定する）
        /// </summary>
        public PickupFlight Flight { get; set; }

        /// <summary>
        /// 飛び始めてからの時間（OnEnterで初期化する）
        /// </summary>
        protected float Elapsed { get; private set; }

        protected Flying()
        {
            this.OnEnter(() => Elapsed = 0f);
        }

        public Type On(in PickupLogic.Input.PhysicsProcess input)
        {
            Vector2 before = Flight.At(Elapsed);
            Elapsed += (float)input.Delta;
            Output(new PickupLogic.Output.Move(Flight.At(Elapsed) - before));
            return Elapsed >= Flight.Duration ? Land() : ToSelf();
        }

        /// <summary>
        /// 着いた
        /// </summary>
        protected virtual Type Land() => To<Drifting>();
    }

    /// <summary>
    /// 倒した位置のまわりに小さく散らばる
    /// </summary>
    public record Scattering : Flying, IGet<PickupLogic.Input.PulseTouched>, IGet<PickupLogic.Input.ShipTouched>
    {
        public Type On(in PickupLogic.Input.PulseTouched input) => To<Attracted>();

        public Type On(in PickupLogic.Input.ShipTouched input) => Collect();
    }

    /// <summary>
    /// 上へ跳ね飛ばされている（途中で船の上を通っても回収されない。船体に着けばそこで回収し、
    /// ほかの所に着けば流れ始める。勢いが緩んだ後は、パルスで引き寄せられる）
    /// </summary>
    public record Bouncing : Flying, IGet<PickupLogic.Input.PulseTouched>
    {
        public Type On(in PickupLogic.Input.PulseTouched input) =>
            Elapsed >= PickupFlight.CATCH_TIME ? To<Attracted>() : ToSelf();

        protected override Type Land() => Flight.OnHull ? Collect() : base.Land();
    }

    /// <summary>
    /// 下に流れている
    /// </summary>
    public record Drifting : PickupState,
        IGet<PickupLogic.Input.PhysicsProcess>,
        IGet<PickupLogic.Input.PulseTouched>,
        IGet<PickupLogic.Input.ShipTouched>
    {
        public Type On(in PickupLogic.Input.PhysicsProcess input)
        {
            IPickup pickup = Get<IPickup>();
            Output(new PickupLogic.Output.Move(Vector2.Down * pickup.FallSpeed * (float)input.Delta));

            // 画面下に流れ切ったら回収されずに消える
            if (pickup.GlobalPosition.Y > pickup.DespawnY)
            {
                Output(new PickupLogic.Output.RemoveSelf());
                return To<Idle>();
            }
            return ToSelf();
        }

        public Type On(in PickupLogic.Input.PulseTouched input) => To<Attracted>();

        public Type On(in PickupLogic.Input.ShipTouched input) => Collect();
    }

    /// <summary>
    /// Shipに吸い寄せられている
    /// </summary>
    public record Attracted : PickupState,
        IGet<PickupLogic.Input.PhysicsProcess>,
        IGet<PickupLogic.Input.ShipTouched>
    {
        /// <summary>
        /// 現在の吸引速度（OnEnterで初期化する）
        /// </summary>
        private float _speed;

        public Attracted()
        {
            this.OnEnter(() => _speed = Get<IPickup>().AttractSpeed);
        }

        public Type On(in PickupLogic.Input.PhysicsProcess input)
        {
            IPickup pickup = Get<IPickup>();
            Vector2 shipPosition = Get<IShip>().CenterMarker.GlobalPosition;
            float delta = (float)input.Delta;

            // 近づくほど加速する
            _speed += pickup.AttractAcceleration * delta;

            Vector2 toShip = shipPosition - pickup.GlobalPosition;
            float step = _speed * delta;
            // 行き過ぎないよう、残りの距離で移動量を制限する
            Vector2 move = toShip.Length() <= step ? toShip : toShip.Normalized() * step;
            Output(new PickupLogic.Output.Move(move));
            Output(new PickupLogic.Output.Pulled(toShip.Normalized() * _speed));
            return ToSelf();
        }

        public Type On(in PickupLogic.Input.ShipTouched input) => Collect();
    }

    /// <summary>
    /// 回収処理（中身を加算してプールへ返す）
    /// </summary>
    protected Type Collect()
    {
        IBattleRepo battleRepo = Get<IBattleRepo>();
        float amount = Get<Contents>().Amount;
        switch (Get<IPickup>().Kind)
        {
            case PickupKind.Scrap:
                battleRepo.AddScrap((int)amount);
                break;
            case PickupKind.Repair:
                battleRepo.RequestShipRepair(amount);
                break;
            default:
                battleRepo.AddEnergy(amount);
                break;
        }
        Output(new PickupLogic.Output.Collected());
        Output(new PickupLogic.Output.RemoveSelf());
        return To<Idle>();
    }
}
