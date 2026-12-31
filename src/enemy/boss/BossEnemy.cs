namespace EternalJourney.Enemy.Boss;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Enemy.Standard;
using EternalJourney.EnemyArm.Base;
using Godot;

/// <summary>
/// 特別な兵装を積んだボスのインターフェース
/// </summary>
public interface IBossEnemy : IStandardEnemy;

/// <summary>
/// 特別な兵装（レーザー・火炎放射など）を積んだボス。
/// 移動・被弾・ふつうの砲は StandardEnemy のままで、兵装（子ノードの EnemyArm）に出現・撃破・時間の経過を伝える
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BossEnemy : StandardEnemy, IBossEnemy
{
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>
    /// 兵装（子ノードから拾う）
    /// </summary>
    private List<IEnemyArm> _arms = new();

    public override void OnResolved()
    {
        base.OnResolved();
        _arms = GetChildren().OfType<IEnemyArm>().ToList();
    }

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);
        // 状態異常で遅くなっている間は、兵装も遅くなる
        float scaled = (float)delta * MoveSpeedFactor;
        foreach (IEnemyArm arm in _arms)
        {
            arm.Advance(scaled);
        }
    }

    public override void Spawn(Vector2 spawnGlobalPosition, float spawnGlobalAngle)
    {
        base.Spawn(spawnGlobalPosition, spawnGlobalAngle);
        foreach (IEnemyArm arm in _arms)
        {
            arm.Activate();
        }
    }

    public override void RemoveSelf()
    {
        foreach (IEnemyArm arm in _arms)
        {
            arm.Deactivate();
        }
        base.RemoveSelf();
    }
}
