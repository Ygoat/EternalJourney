namespace EternalJourney.Support.Companion.BladeRing;

using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Enemy.Base;
using EternalJourney.Support.Companion.State;
using Godot;

/// <summary>
/// 刃輪: 4枚刃のレーザーブレード6つが、自転しながら船のまわりを回り、触れた敵を削り続ける
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BladeRing : BaseCompanion
{
    public override void _Notification(int what) => this.Notify(what);

    protected override CompanionLogic.Settings Settings => new(bonus => bonus.BladeAtk, AssistCatalog.BLADE_INTERVAL);

    #region Exports
    /// <summary>
    /// 回転刃1つの絵（右回り。刃の先が絵の端に近い）
    /// </summary>
    [Export]
    public Texture2D RotorTexture { get; set; } = default!;

    [Export]
    public Material RotorMaterial { get; set; } = default!;
    #endregion Exports

    /// <summary>
    /// 1秒に船を回る角度と、回転刃が自分で回る角度（ラジアン）
    /// </summary>
    private const float ORBIT_SPEED = 1.1f;

    private const float SPIN_SPEED = 10f;

    /// <summary>
    /// 絵の中心から刃の先までが、絵の一辺に占める割合
    /// </summary>
    private const float TEXTURE_REACH = 245f / 512f;

    private static readonly Color _edge = new(0.6f, 0.85f, 1f);

    private readonly Sprite2D[] _rotors = new Sprite2D[AssistCatalog.BLADE_ROTORS];

    private float _orbit = -Mathf.Pi / 2f;

    public void OnReady()
    {
        float size = AssistCatalog.BLADE_LENGTH / TEXTURE_REACH;
        for (int i = 0; i < _rotors.Length; i++)
        {
            _rotors[i] = new Sprite2D
            {
                Texture = RotorTexture,
                Material = RotorMaterial,
                Scale = Vector2.One * size / RotorTexture.GetWidth(),
                Position = AssistCatalog.RotorAt(i, _orbit),
            };
            AddChild(_rotors[i]);
        }
    }

    public override void _Draw() =>
        // 回転刃が通る軌道
        PixelFx.DrawRing(this, Vector2.Zero, AssistCatalog.BLADE_ORBIT, 1, new Color(_edge, 0.2f));

    protected override void OnMoved(float delta)
    {
        _orbit = Mathf.Wrap(_orbit + (ORBIT_SPEED * delta), 0f, Mathf.Tau);
        for (int i = 0; i < _rotors.Length; i++)
        {
            _rotors[i].Position = AssistCatalog.RotorAt(i, _orbit);
            _rotors[i].Rotation += SPIN_SPEED * delta;
        }
    }

    protected override void OnAttacked(float atk)
    {
        foreach (Area2D area in EnemyQuery.Near(GetWorld2D(), GlobalPosition, AssistCatalog.BLADE_REACH, int.MaxValue))
        {
            Vector2 offset = area.GlobalPosition - GlobalPosition;
            if (!AssistCatalog.TouchesRotor(offset, _orbit))
            {
                continue;
            }
            ((IBaseEnemy)area).TakeDamage(atk, DamageKind.Escort);
            SparkBurst.Spawn(GetViewport(), area.GlobalPosition, _edge, count: 5, speed: 260f, lifetime: 0.22f,
                direction: offset.Normalized().Orthogonal(), spreadDeg: 70f);
        }
    }
}
