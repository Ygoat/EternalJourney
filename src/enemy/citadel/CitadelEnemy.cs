namespace EternalJourney.Enemy.Citadel;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Cores.Models.Enemy;
using EternalJourney.Enemy.Citadel.State;
using EternalJourney.Enemy.Standard;
using EternalJourney.Weapon.Standard;
using Godot;

/// <summary>
/// 部位破壊型ボスインターフェース
/// </summary>
public interface ICitadelEnemy : IStandardEnemy
{
}

/// <summary>
/// 部位破壊型ボス。子の砲台（CitadelPart）の壊れ具合で、本体の硬さが変わる
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class CitadelEnemy : StandardEnemy, ICitadelEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public ICitadelEnemyLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Nodes
    /// <summary>
    /// 炉心を覆う隔壁の光（守られている間だけ出す）
    /// </summary>
    [Node]
    public ISprite2D CoreShield { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 砲台（子ノードから拾う）
    /// </summary>
    private List<CitadelPart> _parts = new();

    public override float PartsDur => _parts.Where(part => !part.IsBroken).Sum(part => Mathf.Max(0f, part.Status.CurrentDur));

    public override float PartsMaxDur => _parts.Sum(part => part.Status.MaxDur);

    public override void Setup()
    {
        base.Setup();
        Logic = new CitadelEnemyLogic();
        Binding = Logic.Bind();
    }

    public override void OnResolved()
    {
        base.OnResolved();
        _parts = GetChildren().OfType<CitadelPart>().ToList();
        foreach (CitadelPart part in _parts)
        {
            // 砲台はこのノードと一緒に破棄されるため、購読解除は不要
            part.Broken += OnPartBroken;
        }
        Binding.OnOutput((in CitadelEnemyLogic.Output.ArmorChanged output) =>
        {
            DamageTakenScale = output.DamageTakenScale;
            CoreShield.Visible = !output.Exposed;
            // 本体の砲は、炉心がむき出しになってから撃ち始める
            foreach (IStandardWeapon weapon in GetChildren().OfType<IStandardWeapon>())
            {
                weapon.SetActive(output.Exposed);
            }
        });
        Logic.Start<CitadelEnemyState.Idle>();
    }

    /// <summary>
    /// 出現時の強化は、砲台にも同じ倍率で掛ける
    /// </summary>
    public override void ApplyBuff(EnemyBuff buff)
    {
        base.ApplyBuff(buff);
        foreach (CitadelPart part in GetChildren().OfType<CitadelPart>())
        {
            part.ApplyBuff(buff);
        }
    }

    public override void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle)
    {
        foreach (CitadelPart part in _parts)
        {
            part.Restore();
        }
        base.Spawn(spawnGlobalPosition, spawnGlobalAngle);
        Logic.Input(new CitadelEnemyLogic.Input.Spawned());
    }

    public override void RemoveSelf()
    {
        Logic.Input(new CitadelEnemyLogic.Input.Removed());
        base.RemoveSelf();
    }

    private void OnPartBroken() => Logic.Input(new CitadelEnemyLogic.Input.PartBroken(_parts.Count(part => !part.IsBroken)));
}
