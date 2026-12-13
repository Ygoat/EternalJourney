namespace EternalJourney.Enemy.Base;

using EternalJourney.Cores.Models.Enemy;
using Godot;

/// <summary>
/// 敵の損傷表現（ヒビと黒煙）
/// 機体の Sprite2D の子に置き、損傷段階に応じて表示を切り替えるだけの表示部品
/// </summary>
public partial class EnemyDamageVisual : Node2D
{
    /// <summary>
    /// 最初のヒビ（ヒビが入った段階から表示）
    /// </summary>
    [Export]
    public Sprite2D? Crack1 { get; set; }

    /// <summary>
    /// 追加のヒビ（大破寸前の段階から表示）
    /// </summary>
    [Export]
    public CanvasItem? Crack2 { get; set; }

    /// <summary>
    /// 黒煙（大破寸前の段階から表示）
    /// </summary>
    [Export]
    public CpuParticles2D? Smoke { get; set; }

    private EnemyDamageStage _stage = EnemyDamageStage.Intact;

    public override void _Ready() => Apply(EnemyDamageStage.Intact);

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
        if (Crack1 != null)
        {
            Crack1.Visible = stage >= EnemyDamageStage.Cracked;
        }
        if (Crack2 != null)
        {
            Crack2.Visible = stage >= EnemyDamageStage.Critical;
        }
        if (Smoke != null)
        {
            Smoke.Emitting = stage >= EnemyDamageStage.Critical;
        }
    }
}
