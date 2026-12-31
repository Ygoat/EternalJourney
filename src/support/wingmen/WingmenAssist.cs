namespace EternalJourney.Support.Wingmen;

using System.Collections.Generic;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.Introspection;
using EternalJourney.App.Domain;
using EternalJourney.Battle.Domain;
using EternalJourney.Common.Effects;
using EternalJourney.Cores.Models.Skill;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Cores.Utils;
using EternalJourney.Enemy.Base;
using EternalJourney.Support.Base;
using EternalJourney.Support.Base.State;
using EternalJourney.Support.Common;
using EternalJourney.Weapon.Base;
using Godot;

/// <summary>
/// 僚機: 砲台と同じ武器を積んだ4機が、船のまわりを回りながら撃ち、最後に敵へ突撃して爆発する。
/// 武器の生成は重いので、装備しているときだけバトルの始まりに作り、使い回す
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class WingmenAssist : BaseAssist
{
    public override void _Notification(int what) => this.Notify(what);

    #region Dependencies
    /// <summary>
    /// 進み具合リポジトリ
    /// </summary>
    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    protected override AssistSpec Spec => AssistCatalog.Wingmen;

    /// <summary>
    /// 回る半径（px）と、1秒に回る角度（ラジアン）
    /// </summary>
    private const float ORBIT_RADIUS = 236f;

    private const float ORBIT_SPEED = 0.9f;

    /// <summary>
    /// 船から飛び出して、回る位置に着くまでの時間（秒）
    /// </summary>
    private const float LAUNCH_TIME = 0.4f;

    /// <summary>
    /// 突撃の速さ（px/秒）と、当たったとみなす距離（px）
    /// </summary>
    private const float CHARGE_SPEED = 620f;

    private const float CHARGE_HIT = 34f;

    /// <summary>
    /// 突撃する相手を探す範囲（px）
    /// </summary>
    private const float SEARCH_RANGE = 640f;

    private static readonly Color _accent = new(1f, 0.75f, 0.3f);

    /// <summary>
    /// 僚機1機
    /// </summary>
    private sealed class Wingman
    {
        public required Node2D Body { get; init; }

        public required IStationWeapon? Weapon { get; init; }

        public Area2D? Target { get; set; }

        /// <summary>突撃を終えて爆発したか</summary>
        public bool Spent { get; set; }
    }

    private readonly List<Wingman> _wingmen = new();

    private bool _charging;

    protected override void OnPrepared()
    {
        var instantiator = new Instantiator(GetTree());
        IReadOnlyList<WeaponType> weapons = GameRepo.SelectedWeapons;
        for (int slot = 0; slot < Spec.Count && slot < weapons.Count; slot++)
        {
            WeaponType type = weapons[slot];
            Node2D weapon = instantiator.LoadAndInstantiate<Node2D>(WeaponCatalog.Get(type).ScenePath);
            var station = weapon as IStationWeapon;
            if (station != null)
            {
                station.Auxiliary = new AuxiliaryWeapon(slot, AssistCatalog.WINGMAN_WEAPON_RATE, BySkill: true);
                station.MountedType = type;
                station.MountAtkMultiplier = ProgressRepo.WeaponAtkMultiplier(type) * AssistCatalog.WINGMAN_WEAPON_RATE;
            }
            // 武器の台座は機体が隠すので、武器は機体の下に置く
            var body = new Node2D { Name = $"Wingman{slot}" };
            body.AddChild(weapon);
            body.AddChild(new DroneBody { Accent = _accent, Scale = Vector2.One * 1.5f });
            AddChild(body);
            station?.SetActive(false);
            _wingmen.Add(new Wingman { Body = body, Weapon = station });
        }
    }

    protected override void OnBegun(float duration)
    {
        _charging = false;
        foreach (Wingman wingman in _wingmen)
        {
            wingman.Spent = false;
            wingman.Target = null;
            wingman.Body.Position = Vector2.Zero;
            wingman.Body.Visible = true;
            wingman.Weapon?.SetActive(true);
        }
    }

    protected override void OnAdvanced(AssistLogic.Output.Advanced time)
    {
        if (time.Remaining <= AssistCatalog.WINGMAN_CHARGE_TIME)
        {
            Charge(time.Delta);
            return;
        }
        float reach = ORBIT_RADIUS * Mathf.Ease(Mathf.Min(1f, time.Elapsed / LAUNCH_TIME), 0.4f);
        for (int i = 0; i < _wingmen.Count; i++)
        {
            float angle = (time.Elapsed * ORBIT_SPEED) + ((i + 0.5f) * Mathf.Tau / _wingmen.Count);
            _wingmen[i].Body.Position = Vector2.FromAngle(angle) * reach;
            // 進む向き（円の接線）を向く
            _wingmen[i].Body.Rotation = angle + (Mathf.Pi / 2f);
        }
    }

    /// <summary>
    /// 近い敵から順に1機ずつ狙い、ぶつかった所で爆発する
    /// </summary>
    private void Charge(float delta)
    {
        if (!_charging)
        {
            _charging = true;
            IReadOnlyList<Area2D> enemies = EnemyQuery.Near(GetWorld2D(), GlobalPosition, SEARCH_RANGE, _wingmen.Count);
            for (int i = 0; i < _wingmen.Count; i++)
            {
                _wingmen[i].Weapon?.SetActive(false);
                _wingmen[i].Target = enemies.Count > 0 ? enemies[i % enemies.Count] : null;
            }
        }
        foreach (Wingman wingman in _wingmen.Where(w => !w.Spent))
        {
            Node2D body = wingman.Body;
            if (wingman.Target is Area2D target && IsInstanceValid(target) && target.IsInsideTree())
            {
                body.GlobalRotation = body.GlobalPosition.AngleToPoint(target.GlobalPosition);
                if (body.GlobalPosition.DistanceTo(target.GlobalPosition) <= CHARGE_HIT)
                {
                    Explode(wingman);
                    continue;
                }
            }
            body.GlobalPosition += Vector2.FromAngle(body.GlobalRotation) * CHARGE_SPEED * delta;
        }
    }

    private void Explode(Wingman wingman)
    {
        wingman.Spent = true;
        wingman.Body.Visible = false;
        Vector2 position = wingman.Body.GlobalPosition;
        BattleRepo.RequestBlast(new BlastRequest(position, Spec.Radius, Spec.Damage, Heavy: true, Kind: DamageKind.Skill));
        FlashLights.Flash(this, position, _accent, Spec.Radius * 2f, 1.5f, 0.3f);
    }

    protected override void OnEnded()
    {
        // 時間切れのときは、その場で爆発する。途中で打ち切られた（船が沈んだ）ときは、ただ消える
        foreach (Wingman wingman in _wingmen)
        {
            wingman.Weapon?.SetActive(false);
            if (_charging && !wingman.Spent)
            {
                Explode(wingman);
            }
        }
        base.OnEnded();
    }
}
