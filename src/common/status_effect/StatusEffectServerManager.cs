namespace EternalJourney.Common.StatusEffect;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Godot;

/// <summary>
/// 状態異常付与マネージャーインターフェース
/// </summary>
public interface IStatusEffectServerManager : INode
{
}

/// <summary>
/// 状態異常付与マネージャークラス
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class StatusEffectServerManager : Node, IStatusEffectServerManager
{
    public override void _Notification(int what) => this.Notify(what);

    // 状態異常ごとの、掛かる確率（状態異常が増えても変更不要）
    private readonly Dictionary<Type, float> _chances = new();

    /// <summary>
    /// 掛かる確率を決める（0 なら掛からない。1 なら必ず掛かる）
    /// </summary>
    public void Configure<T>(float chance) where T : StatusEffect => _chances[typeof(T)] = chance;

    /// <summary>
    /// 確率に従って状態異常を掛ける
    /// </summary>
    /// <param name="manager">受ける敵</param>
    /// <param name="roll">0 以上 1 未満の乱数</param>
    public void Apply(IStatusEffectReceiverManager manager, Func<double> roll)
    {
        foreach ((Type type, float chance) in _chances)
        {
            if (chance >= 1f || (chance > 0f && roll() < chance))
            {
                manager.Get(type)?.Apply();
            }
        }
    }
}
