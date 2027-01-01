namespace EternalJourney.Enemy.Base;

using EternalJourney.Cores.Models.Enemy;
using Godot;

/// <summary>
/// 敵の損傷表現（被弾の穴・亀裂と黒煙）
/// 機体の Sprite2D の子に置き、損傷段階に応じて機体の材質と煙を切り替えるだけの表示部品
/// </summary>
public partial class EnemyDamageVisual : Node2D
{
    /// <summary>
    /// 機体に亀裂を刻む材質（傷の向きが違うものを並べ、敵ごとに1つ選ぶ。材質は全部の敵で共有する）
    /// </summary>
    [Export]
    public Godot.Collections.Array<Material> CrackedMaterials { get; set; } = new();

    /// <summary>
    /// 大破寸前の材質（穴が増え、裂け目の奥が燃える。並びは CrackedMaterials と同じ）
    /// </summary>
    [Export]
    public Godot.Collections.Array<Material> CriticalMaterials { get; set; } = new();

    /// <summary>
    /// 黒煙（大破寸前の段階から表示）
    /// </summary>
    [Export]
    public CpuParticles2D? Smoke { get; set; }

    private EnemyDamageStage _stage = EnemyDamageStage.Intact;

    private Sprite2D? _hull;

    /// <summary>
    /// この敵が使う傷の番号
    /// </summary>
    private int _variant;

    public override void _Ready()
    {
        _hull = GetParentOrNull<Sprite2D>();
        // 同じ敵が並んでも、傷が同じに見えないようにする
        _variant = (int)(GD.Randi() % (uint)CrackedMaterials.Count);
        Apply(EnemyDamageStage.Intact);
    }

    /// <summary>
    /// 損傷段階を表示に反映する（同じ段階なら何もしない）
    /// </summary>
    public void SetStage(EnemyDamageStage stage)
    {
        if (stage == _stage)
        {
            return;
        }
        Apply(stage);
    }

    private void Apply(EnemyDamageStage stage)
    {
        _stage = stage;
        if (_hull != null)
        {
            _hull.Material = stage switch
            {
                EnemyDamageStage.Critical => CriticalMaterials[_variant],
                EnemyDamageStage.Cracked => CrackedMaterials[_variant],
                _ => null,
            };
        }
        if (Smoke != null)
        {
            Smoke.Emitting = stage >= EnemyDamageStage.Critical;
        }
    }
}
