namespace EternalJourney.Enemy.Base.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.StatusEffect.Domain;
using EternalJourney.Cores.Models.Status;
using EternalJourney.Cores.Models.Weapon;

/// <summary>
/// エネミーロジックインターフェース
/// </summary>
public interface IBaseEnemyLogic : ILogicBlock;

/// <summary>
/// エネミーロジック
/// </summary>
[Meta]
public partial class BaseEnemyLogic : LogicBlock, IBaseEnemyLogic
{
    public BaseEnemyLogic()
    {
        // ステートを事前確保
        Set(new BaseEnemyState.DummyState());
    }

    /// <summary>
    /// 状態異常の表示（属性ごとに1つにまとめる。Lv1 は絵だけで、文字は添えない）
    /// </summary>
    public static IReadOnlyList<StatusBadge> BadgesOf(StatusHolder status) => Enum.GetValues<StatusElement>()
        .Select(element => (Element: element, Level: status.LevelOf(element), Count: status.CountOf(element)))
        .Where(badge => badge.Level > 0)
        .Select(badge => new StatusBadge(
            badge.Element, badge.Level, badge.Level < 2 ? "" : $"Lv{badge.Level}{(badge.Count > 1 ? $"×{badge.Count}" : "")}"))
        .ToArray();

    /// <summary>
    /// デバッグ表示（武器枠ごとのゲージ・伝染分・続いている反応・混乱などの残り時間）
    /// </summary>
    public static string DebugTextOf(StatusHolder status)
    {
        string Gauge(string name, StatusGauge gauge) => gauge.Element is StatusElement element && gauge.Level > 0
            ? $"\n{name}:{StatusElements.NameOf(element)} {gauge.Value:0} Lv{gauge.Level}{(gauge.IsLv3 ? $" {gauge.Lv3Remaining:0.0}s" : "")}"
            : "";
        string Timer(string name, float seconds) => seconds > 0f ? $"\n{name} {seconds:0.0}s" : "";
        return string.Concat(status.Slots.Select((gauge, slot) => Gauge($"枠{slot + 1}", gauge)))
            + string.Concat(Enum.GetValues<StatusElement>().Select(element => Gauge("伝染", status.InfectedOf(element))))
            + string.Concat(StatusReactions.All.Where(def => status.IsActive(def.Reaction))
                .Select(def => $"\n[{def.Name}{(status.IsEnhanced(def.Reaction) ? "+" : "")}]"))
            + Timer("混乱", status.ControlRemaining) + Timer("混乱の休み", status.ControlCooldown) + Timer("停止", status.StopRemaining);
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// 弾以外のダメージ（レーザー・放射・爆発・SP）
        /// </summary>
        public readonly record struct Damaged(float Damage, DamageKind Kind, WeaponSource? Source = null);

        /// <summary>
        /// 状態異常・掛け合わせによるダメージ
        /// </summary>
        public readonly record struct StatusDamaged(StatusDamage Damage);

        /// <summary>
        /// 掛かっている状態異常が変わった
        /// </summary>
        /// <param name="Status">状態異常（戦場を離れたら null）</param>
        public readonly record struct StatusChanged(StatusHolder? Status);

        /// <summary>
        /// もうすぐ起爆する
        /// </summary>
        public readonly record struct DetonationWarned;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 減少後耐久値
        /// </summary>
        public readonly record struct ReduceDurability(float ReducedDurability);

        /// <summary>
        /// 状態異常を表示する
        /// </summary>
        /// <param name="Badges">掛かっている状態異常</param>
        /// <param name="Confused">混乱しているか（武器がほかの敵を狙う）</param>
        /// <param name="Stopped">停止しているか</param>
        public readonly record struct StatusShown(IReadOnlyList<StatusBadge> Badges, bool Confused, bool Stopped);

        /// <summary>
        /// 起爆の前ぶれとして点滅させる
        /// </summary>
        public readonly record struct Blink;
    }
}

/// <summary>
/// 状態定義
/// </summary>
[StateDiagram]
public abstract partial record BaseEnemyState : LogicBlockState
{
    /// <summary>
    /// スポーン待機
    /// </summary>
    public record DummyState : BaseEnemyState, IGet<BaseEnemyLogic.Input.Damaged>, IGet<BaseEnemyLogic.Input.StatusDamaged>,
        IGet<BaseEnemyLogic.Input.StatusChanged>, IGet<BaseEnemyLogic.Input.DetonationWarned>
    {
        public DummyState()
        {
        }

        public Type On(in BaseEnemyLogic.Input.Damaged input) =>
            Reduce(Get<IBattleRepo>().HitEnemy(Get<IBaseEnemy>(), input.Damage, input.Kind, input.Source));

        public Type On(in BaseEnemyLogic.Input.StatusDamaged input) =>
            Reduce(Get<IBattleRepo>().HitEnemy(Get<IBaseEnemy>(), input.Damage));

        private Type Reduce(float durability)
        {
            Output(new BaseEnemyLogic.Output.ReduceDurability(durability));
            return ToSelf();
        }

        public Type On(in BaseEnemyLogic.Input.StatusChanged input)
        {
            Output(input.Status is StatusHolder status
                ? new BaseEnemyLogic.Output.StatusShown(BaseEnemyLogic.BadgesOf(status), status.IsConfused, !status.CanShoot)
                : new BaseEnemyLogic.Output.StatusShown(Array.Empty<StatusBadge>(), false, false));
            return ToSelf();
        }

        public Type On(in BaseEnemyLogic.Input.DetonationWarned input)
        {
            Output(new BaseEnemyLogic.Output.Blink());
            return ToSelf();
        }
    }
}
