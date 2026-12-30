namespace EternalJourney.ChainBlast;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.StatusEffect;
using EternalJourney.ChainBlast.State;
using EternalJourney.Cores.Consts;
using EternalJourney.Enemy.Base;
using Godot;

/// <summary>
/// 敵船の爆発インターフェース
/// </summary>
public interface IChainBlast : INode2D
{
}

/// <summary>
/// 敵船の爆発。爆発の範囲内にいる敵を物理クエリで探し、距離に応じたダメージを与える。
/// 撃破の通知は当たり判定の処理中に来ることがあるため、クエリは次の物理フレームでまとめて行う
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class ChainBlast : Node2D, IChainBlast
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IChainBlastLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    /// <summary>
    /// 次の物理フレームで処理する爆発
    /// </summary>
    private readonly Queue<ChainBlastLogic.Output.Blast> _pending = new();

    private readonly CircleShape2D _shape = new();

    public void Setup()
    {
        Logic = new ChainBlastLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(BattleRepo);
        Binding.OnOutput((in ChainBlastLogic.Output.Blast output) => _pending.Enqueue(output));
        Logic.Start<ChainBlastState.Listening>();
        SetPhysicsProcess(true);
    }

    public void OnPhysicsProcess(double delta)
    {
        int count = _pending.Count;
        for (int i = 0; i < count; i++)
        {
            Explode(_pending.Dequeue());
        }
    }

    private void Explode(ChainBlastLogic.Output.Blast blast)
    {
        _shape.Radius = blast.Radius;
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = _shape,
            Transform = new Transform2D(0f, blast.Position),
            CollideWithAreas = true,
            CollideWithBodies = false,
            CollisionMask = CollisionEntity.Enemy,
        };
        foreach (Godot.Collections.Dictionary hit in GetWorld2D().DirectSpaceState.IntersectShape(query, 64))
        {
            if (hit["collider"].AsGodotObject() is not IBaseEnemy enemy || ReferenceEquals(enemy, blast.Source))
            {
                continue;
            }
            if (blast.SpreadsPoison)
            {
                enemy.StatusEffectReceiverManager.Get<PoisonEffect>()?.Apply();
            }
            float damage = ChainBlastLogic.DamageAt(blast.Damage, blast.Radius, enemy.GlobalPosition.DistanceTo(blast.Position));
            if (damage > 0f)
            {
                enemy.TakeDamage(damage, blast.Kind, blast.Weapon);
            }
        }
    }

    public void OnExitTree()
    {
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
