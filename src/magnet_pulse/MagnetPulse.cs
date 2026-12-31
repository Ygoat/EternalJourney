namespace EternalJourney.MagnetPulse;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Cores.Consts;
using EternalJourney.MagnetPulse.State;
using EternalJourney.Battle.Domain;
using Godot;

/// <summary>
/// 磁気パルスインターフェース
/// </summary>
public interface IMagnetPulse : IArea2D;

/// <summary>
/// 磁気パルスクラス（Ship中央から一定間隔で円状に広がり、回収物を引き寄せる）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class MagnetPulse : Area2D, IMagnetPulse
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    /// <summary>
    /// 磁気パルスロジック
    /// </summary>
    public IMagnetPulseLogic MagnetPulseLogic { get; set; } = default!;

    /// <summary>
    /// 磁気パルスロジックバインド
    /// </summary>
    public LogicBlock.Binding MagnetPulseBinding { get; set; } = default!;

    /// <summary>
    /// 広がり終わった波が消えていく動き
    /// </summary>
    private Tween? _fade;
    #endregion State

    #region Exports
    /// <summary>
    /// 発射間隔（秒）
    /// </summary>
    [Export]
    public float Interval { get; set; } = 2.2f;

    /// <summary>
    /// 最大半径（px）。強化なしでは画面の左右の端にぎりぎり届かず、落ちた物の3割ほどを取りこぼす。
    /// 格納庫の回収装置と研究の回収範囲拡大で広がり、取りこぼしが減る
    /// </summary>
    [Export]
    public float MaxRadius { get; set; } = 340f;

    /// <summary>
    /// 拡大速度（px/秒）
    /// </summary>
    [Export]
    public float ExpandSpeed { get; set; } = 640f;

    /// <summary>
    /// 広がり終わった波が、船へ吸い込まれながら消えるまでの時間（秒）
    /// </summary>
    [Export]
    public float FadeTime { get; set; } = 0.45f;
    #endregion Exports

    #region Nodes
    [Node]
    public CollisionShape2D CollisionShape2D { get; set; } = default!;

    /// <summary>
    /// 波の絵（縁の輪・尾・内向きの矢印。描き方は magnet_wave.gdshader）
    /// </summary>
    [Node]
    public ColorRect Wave { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();
    #endregion Dependencies

    public void Setup()
    {
        MagnetPulseLogic = new MagnetPulseLogic();
        MagnetPulseBinding = MagnetPulseLogic.Bind();

        // パルス層に置く。回収物の側が検知するため、自身は何も検知しない
        CollisionLayer = CollisionEntity.MagnetPulse;
        CollisionMask = 0;
        Monitoring = false;
    }

    public void OnResolved()
    {
        MagnetPulseLogic.Set(BattleRepo);
        MagnetPulseLogic.Set(new MagnetPulseLogic.Settings(Interval, MaxRadius, ExpandSpeed));

        MagnetPulseBinding
            .OnOutput((in MagnetPulseLogic.Output.Expanded output) =>
            {
                ((CircleShape2D)CollisionShape2D.Shape).Radius = output.Radius;
                CollisionShape2D.SetDeferred(CollisionShape2D.PropertyName.Disabled, false);
                ShowWave(output.Radius, output.Reach);
            })
            .OnOutput((in MagnetPulseLogic.Output.Ended _) =>
            {
                CollisionShape2D.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
                FadeWave();
            });

        MagnetPulseLogic.Start<MagnetPulseState.Waiting>();
        SetPhysicsProcess(true);
    }

    public void OnPhysicsProcess(double delta)
    {
        MagnetPulseLogic.Input(new MagnetPulseLogic.Input.PhysicsProcess(delta));
    }

    private void ShowWave(float radius, float reach)
    {
        _fade?.Kill();
        Wave.Visible = true;
        // 縁の光がはみ出す分だけ広く取る
        Wave.Size = Vector2.One * (reach + WAVE_MARGIN) * 2f;
        Wave.Position = -Wave.Size / 2f;
        var material = (ShaderMaterial)Wave.Material;
        material.SetShaderParameter("size", Wave.Size.X);
        material.SetShaderParameter("radius", radius);
        material.SetShaderParameter("reach", reach);
        material.SetShaderParameter("fade", 0f);
    }

    private void FadeWave()
    {
        if (!Wave.Visible)
        {
            return;
        }
        _fade?.Kill();
        _fade = CreateTween();
        _fade.TweenProperty(Wave.Material, "shader_parameter/fade", 1f, FadeTime).From(0f);
        _fade.TweenProperty(Wave, "visible", false, 0f);
    }

    /// <summary>
    /// 届く距離の外に残す余白（px）
    /// </summary>
    private const float WAVE_MARGIN = 12f;

    public void OnExitTree()
    {
        MagnetPulseBinding.Dispose();
        ((System.IDisposable)MagnetPulseLogic).Dispose();
    }
}
