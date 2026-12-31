namespace EternalJourney.WeaponMount;

using System;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Utils;
using EternalJourney.Game.Domain;
using EternalJourney.Weapon.Base;
using EternalJourney.WeaponMount.State;
using Godot;

/// <summary>
/// 武器搭載インターフェース
/// </summary>
public interface IWeaponMount : INode2D
{
}

/// <summary>
/// 武器搭載クラス（銃座の位置を持ち、指示された武器シーンを生成して配置する）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class WeaponMount : Node2D, IWeaponMount
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IWeaponMountLogic Logic { get; set; } = default!;
    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// 搭載する武器の拡大率
    /// </summary>
    [Export]
    public Vector2 WeaponScale { get; set; } = new(2f, 2f);

    /// <summary>
    /// 追加砲塔の拡大率（銃座の武器と見分けが付くよう、少し小さくする）
    /// </summary>
    [Export]
    public Vector2 ExtraScale { get; set; } = new(2f, 2f);

    /// <summary>
    /// 追加砲塔の、銃座からのずれ（x は船の外側、y は船の中央の向き）
    /// </summary>
    [Export]
    public Vector2 ExtraOffset { get; set; } = new(34f, 46f);
    #endregion Exports

    #region Nodes
    [Node]
    public IMarker2D Slot0 { get; set; } = default!;

    [Node]
    public IMarker2D Slot1 { get; set; } = default!;

    [Node]
    public IMarker2D Slot2 { get; set; } = default!;

    [Node]
    public IMarker2D Slot3 { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    [Dependency]
    public IGameRepo GameRepo => this.DependOn<IGameRepo>();

    /// <summary>
    /// 進み具合リポジトリ
    /// </summary>
    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    public void Setup()
    {
        Logic = new WeaponMountLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Logic.Set(GameRepo);
        Logic.Set(ProgressRepo);
        Binding.OnOutput((in WeaponMountLogic.Output.Mount output) => Mount(output.Slot, output.Type, output.ScenePath, output.AtkMultiplier))
            .OnOutput((in WeaponMountLogic.Output.MountExtra output) => MountExtra(output))
            .OnOutput((in WeaponMountLogic.Output.StandDown _) =>
            {
                foreach (IStationWeapon weapon in GetChildren().OfType<IStationWeapon>())
                {
                    weapon.SetActive(false);
                }
            });
        Logic.Start<WeaponMountState.Waiting>();
    }

    /// <summary>
    /// 武器シーンを生成して銃座に置く
    /// </summary>
    private void Mount(int slot, WeaponType type, string scenePath, float atkMultiplier)
    {
        Node2D weapon = new Instantiator(GetTree()).LoadAndInstantiate<Node2D>(scenePath);
        weapon.Name = $"Weapon{slot}";
        weapon.Position = SlotPosition(slot);
        weapon.Scale = WeaponScale;
        if (weapon is IStationWeapon station)
        {
            station.StationIndex = slot;
            station.MountedType = type;
            station.MountAtkMultiplier = atkMultiplier;
        }
        AddChild(weapon);
    }

    /// <summary>
    /// 銃座のとなりに追加砲塔を置く
    /// </summary>
    private void MountExtra(WeaponMountLogic.Output.MountExtra extra)
    {
        Node2D weapon = new Instantiator(GetTree()).LoadAndInstantiate<Node2D>(extra.ScenePath);
        Vector2 station = SlotPosition(extra.Place);
        weapon.Name = $"Extra{extra.Place}";
        weapon.Position = station + new Vector2(Mathf.Sign(station.X) * ExtraOffset.X, -Mathf.Sign(station.Y) * ExtraOffset.Y);
        weapon.Scale = ExtraScale;
        if (weapon is IStationWeapon mounted)
        {
            mounted.Auxiliary = extra.Auxiliary;
            mounted.MountedType = extra.Type;
            mounted.MountAtkMultiplier = extra.AtkMultiplier;
        }
        AddChild(weapon);
        FlashLights.Flash(this, weapon.GlobalPosition, new Color(0.6f, 0.9f, 1f), 90f, 1.4f, 0.4f);
    }

    private Vector2 SlotPosition(int slot) => slot switch
    {
        0 => Slot0.Position,
        1 => Slot1.Position,
        2 => Slot2.Position,
        3 => Slot3.Position,
        _ => Vector2.Zero,
    };

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
