namespace EternalJourney.WeaponMount.State;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using Chickensoft.Sync.Primitives;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Game.Domain;

/// <summary>
/// 武器搭載ロジックインターフェース
/// </summary>
public interface IWeaponMountLogic : ILogicBlock;

/// <summary>
/// 武器搭載ロジック（バトル開始時に、選択された武器を各銃座へ搭載する。研究の追加砲塔は、カードを取るたびに銃座のとなりへ足す）
/// </summary>
[Meta]
public partial class WeaponMountLogic : LogicBlock, IWeaponMountLogic
{
    public WeaponMountLogic()
    {
        // ステートを事前確保
        Set(new WeaponMountState.Waiting());
        Set(new WeaponMountState.Mounted());
    }

    /// <summary>
    /// 入力定義
    /// </summary>
    public static class Input
    {
        /// <summary>
        /// バトル開始（Repo から通知）
        /// </summary>
        public readonly record struct BattleStarted;
    }

    /// <summary>
    /// 出力定義
    /// </summary>
    public static class Output
    {
        /// <summary>
        /// 銃座に武器を搭載する
        /// </summary>
        /// <param name="Slot">銃座の番号</param>
        /// <param name="Type">武器の種類</param>
        /// <param name="ScenePath">武器シーンのパス</param>
        /// <param name="AtkMultiplier">威力の倍率</param>
        public readonly record struct Mount(int Slot, WeaponType Type, string ScenePath, float AtkMultiplier);

        /// <summary>
        /// 銃座のとなりに追加砲塔を足す（乗員は要らない）
        /// </summary>
        /// <param name="Place">となりの銃座の番号</param>
        /// <param name="Type">武器の種類</param>
        /// <param name="ScenePath">武器シーンのパス</param>
        /// <param name="AtkMultiplier">威力の倍率（追加砲塔の割合を掛けた後）</param>
        /// <param name="Auxiliary">補助の武器としての設定</param>
        public readonly record struct MountExtra(int Place, WeaponType Type, string ScenePath, float AtkMultiplier, AuxiliaryWeapon Auxiliary);

        /// <summary>
        /// すべての武器が撃つのをやめる
        /// </summary>
        public readonly record struct StandDown;
    }
}

/// <summary>
/// 武器搭載状態定義
/// </summary>
[StateDiagram]
public abstract partial record WeaponMountState : LogicBlockState
{
    /// <summary>
    /// バトル開始待ち
    /// </summary>
    public record Waiting : WeaponMountState, IGet<WeaponMountLogic.Input.BattleStarted>
    {
        public Waiting()
        {
            this.OnEnter(() => Get<IBattleRepo>().BattleStarted += OnBattleStarted);
            this.OnExit(() => Get<IBattleRepo>().BattleStarted -= OnBattleStarted);
        }

        private void OnBattleStarted() => Input(new WeaponMountLogic.Input.BattleStarted());

        public Type On(in WeaponMountLogic.Input.BattleStarted input) => To<Mounted>();
    }

    /// <summary>
    /// 搭載済み
    /// </summary>
    public record Mounted : WeaponMountState
    {
        private AutoValue<bool>.Binding? _sunkBinding;

        /// <summary>
        /// となりが空いている銃座（OnEnterで初期化する）
        /// </summary>
        private readonly List<int> _freePlaces = new();

        public Mounted()
        {
            this.OnEnter(() =>
            {
                IReadOnlyList<WeaponType> weapons = Get<IGameRepo>().SelectedWeapons;
                for (int slot = 0; slot < WeaponCatalog.SLOT_COUNT; slot++)
                {
                    WeaponType type = slot < weapons.Count ? weapons[slot] : WeaponCatalog.DefaultLoadout[slot];
                    Output(new WeaponMountLogic.Output.Mount(
                        slot, type, WeaponCatalog.Get(type).ScenePath, Get<IProgressRepo>().WeaponAtkMultiplier(type)));
                }
                _freePlaces.Clear();
                _freePlaces.AddRange(Enumerable.Range(0, WeaponCatalog.MAX_EXTRA_TURRETS));
                Get<IBattleRepo>().ResearchCardApplied += OnCardApplied;
                _sunkBinding = Get<IBattleRepo>().ShipSunk.Bind();
                _sunkBinding.OnValue(OnSunkChanged);
            });
            this.OnExit(() =>
            {
                _sunkBinding?.Dispose();
                _sunkBinding = null;
                Get<IBattleRepo>().ResearchCardApplied -= OnCardApplied;
            });
        }

        /// <summary>
        /// 追加砲塔のカードを取った：空いている場所からランダムに選んで足す
        /// </summary>
        private void OnCardApplied(ResearchCard card)
        {
            if (card.Weapon is not WeaponType type || _freePlaces.Count == 0)
            {
                return;
            }
            int index = Math.Min(_freePlaces.Count - 1, (int)(Get<IBattleRepo>().Roll() * _freePlaces.Count));
            int place = _freePlaces[index];
            _freePlaces.RemoveAt(index);
            float rate = ResearchCardCatalog.Get(card.Type).ValueOf(card.Rarity) / 100f;
            Output(new WeaponMountLogic.Output.MountExtra(
                place, type, WeaponCatalog.Get(type).ScenePath, Get<IProgressRepo>().WeaponAtkMultiplier(type) * rate,
                new AuxiliaryWeapon(WeaponCatalog.SLOT_COUNT + place, rate, BySkill: false)));
        }

        private void OnSunkChanged(bool sunk)
        {
            if (sunk)
            {
                Output(new WeaponMountLogic.Output.StandDown());
            }
        }
    }
}
