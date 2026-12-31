namespace EternalJourney.Weapon.Continuous;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.Common.BaseEntity;
using EternalJourney.Battle.Domain;
using EternalJourney.Cores.Models.Crews;
using EternalJourney.Cores.Models.Research;
using EternalJourney.Cores.Models.Weapon;
using EternalJourney.Crew.Domain;
using EternalJourney.Radar;
using EternalJourney.Weapon.Base;
using EternalJourney.Weapon.Continuous.State;
using EternalJourney.WeaponTrait;
using Godot;

/// <summary>
/// 継続照射武器インターフェース
/// </summary>
public interface IContinuousWeapon : IBaseWeapon;

/// <summary>
/// 継続照射武器クラス（レーザー・放射武器の共通部分）
/// ターゲットがいる間、その方向へ照射し続ける。形状の更新は派生クラスが行う。
/// 距離の単位は武器ローカル座標（Ship上では武器の拡大率が掛かって表示される）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class ContinuousWeapon : BaseWeapon, IContinuousWeapon, IStationWeapon
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    /// <summary>
    /// 継続照射武器ロジック
    /// </summary>
    public IContinuousWeaponLogic ContinuousWeaponLogic { get; set; } = default!;

    /// <summary>
    /// 継続照射武器ロジックバインド
    /// </summary>
    public LogicBlock.Binding ContinuousWeaponBinding { get; set; } = default!;

    /// <summary>
    /// ターゲット方向
    /// </summary>
    public Vector2 TargetDirection { get; set; }
    #endregion State

    #region Exports
    /// <summary>
    /// 回転速度
    /// </summary>
    [Export]
    public float RotationSpeed { get; set; } = 0.05f;

    /// <summary>
    /// 到達距離の伸びる速さ（武器ローカル座標/秒）
    /// </summary>
    [Export]
    public float ExtendSpeed { get; set; } = 500f;

    /// <summary>
    /// 最大到達距離（武器ローカル座標）
    /// </summary>
    [Export]
    public float MaxReach { get; set; } = 250f;

    /// <summary>
    /// ダメージ間隔（秒）
    /// </summary>
    [Export]
    public float DamageInterval { get; set; } = 0.1f;

    /// <summary>
    /// 1回あたりのダメージ
    /// </summary>
    [Export]
    public float Atk { get; set; } = 1f;

    /// <summary>
    /// 武器特性（リロード・オーバーヒート・チャージ・バッテリー。未設定は特性なし）
    /// </summary>
    [Export]
    public WeaponTraitConfig? TraitConfig { get; set; }

    /// <summary>
    /// 銃座番号（船の武器は 0〜3。-1 はクルー不要）
    /// </summary>
    [Export]
    public int StationIndex { get; set; } = -1;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public float MountAtkMultiplier { get; set; } = 1f;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public WeaponType MountedType { get; set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public AuxiliaryWeapon? Auxiliary { get; set; }

    /// <summary>
    /// 武器の種類（クルーのパッシブの対象判定に使う）
    /// </summary>
    [Export]
    public WeaponKind Kind { get; set; } = WeaponKind.Laser;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// 照射口マーカー
    /// </summary>
    [Node]
    public IMarker2D Marker2D { get; set; } = default!;

    /// <summary>
    /// 武器の中心マーカー
    /// </summary>
    [Node]
    public IMarker2D CenterMarker { get; set; } = default!;

    /// <summary>
    /// レーダー
    /// </summary>
    [Node]
    public IRadar Radar { get; set; } = default!;

    /// <summary>
    /// 継続ダメージ判定エリア
    /// </summary>
    [Node]
    public ContinuousDamageArea DamageArea { get; set; } = default!;

    /// <summary>
    /// 武器特性
    /// </summary>
    [Node]
    public IWeaponTrait WeaponTrait { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    /// <summary>
    /// バトルリポジトリ（研究効果の参照に使う）
    /// </summary>
    [Dependency]
    public IBattleRepo BattleRepo => this.DependOn<IBattleRepo>();

    /// <summary>
    /// クルーリポジトリ（銃座の操作状況と補正）
    /// </summary>
    [Dependency]
    public ICrewRepo CrewRepo => this.DependOn<ICrewRepo>();
    #endregion Dependencies

    /// <summary>
    /// 銃座のクルーによる補正
    /// </summary>
    private CrewBonus _crewBonus = CrewBonus.None;

    public override void Setup()
    {
        base.Setup();
        ContinuousWeaponLogic = new ContinuousWeaponLogic();
        ContinuousWeaponBinding = ContinuousWeaponLogic.Bind();
    }

    public override void OnResolved()
    {
        base.OnResolved();

        ContinuousWeaponLogic.Set(new ContinuousWeaponLogic.Settings(ExtendSpeed, MaxReach, DamageInterval));
        ContinuousWeaponLogic.Set(BattleRepo);

        // 継続ダメージ判定に効果を伝える
        DamageArea.Atk = Atk;
        DamageArea.Source = this.Source();

        ContinuousWeaponBinding
            .OnOutput((in ContinuousWeaponLogic.Output.Idling _) =>
            {
                SetPhysicsProcess(false);
                DamageArea.SetActive(false);
                OnChannelEnded();
                NotifyBeam(false);
            })
            .OnOutput((in ContinuousWeaponLogic.Output.Channeling _) =>
            {
                SetPhysicsProcess(true);
                DamageArea.SetActive(true);
                NotifyBeam(true);
            })
            .OnOutput((in ContinuousWeaponLogic.Output.ReachChanged output) =>
            {
                OnReachChanged(output.Reach);
            })
            .OnOutput((in ContinuousWeaponLogic.Output.DamageTick _) =>
            {
                // 武器特性で撃てないときは照射を止める（撃てるようになったら再開）
                if (!CanChannel())
                {
                    ContinuousWeaponLogic.Input(new ContinuousWeaponLogic.Input.StopChannel());
                    return;
                }
                float multiplier = WeaponTrait.DamageMultiplier * _crewBonus.AtkMultiplier * MountAtkMultiplier * LinePower;
                OnDamageDealt(DamageArea.DealDamage(multiplier), multiplier);
                WeaponTrait.NotifyFired();
            });

        // 武器特性: 敵を捕捉しているかを渡し、撃てるようになったら照射を再開する
        WeaponTrait.EngagedProvider = HasTarget;
        WeaponTrait.Released += OnTraitReleased;
        WeaponTrait.GaugeVisible = Auxiliary == null;
        WeaponTrait.Configure(TraitConfig);
        // 研究（装填高速化）が増えたら撃てない時間を縮め直す
        BattleRepo.ResearchChanged += ApplyLockTimeScale;
        ApplyLockTimeScale();
        BattleRepo.BuffChanged += OnBuffChanged;
        OnBuffChanged();

        // クルー: 銃座の操作者が変わったら補正を取り直し、照射の可否を見直す
        if (StationIndex >= 0)
        {
            CrewRepo.StationChanged += OnStationChanged;
            ApplyCrewBonus();
            SetProcess(true);
        }

        // 敵発見・未発見イベント
        Radar.Prefers = this.TargetPreference(BattleRepo.Status);
        Radar.Searched += OnSearched;
        Radar.NotSearched += OnNotSearched;

        ContinuousWeaponLogic.Start<ContinuousWeaponState.Idle>();
    }

    public override void OnPhysicsProcess(double delta)
    {
        base.OnPhysicsProcess(delta);

        // レーダーで索敵された敵のうち一番近い敵の方向へ向ける
        Area2D? enemy = Radar.OnAreaEnemies.FirstOrDefault();
        if (enemy != null)
        {
            TargetDirection = CenterMarker.GlobalPosition.DirectionTo(
                enemy is IBaseEntity entity ? entity.AimPointFrom(CenterMarker.GlobalPosition) : enemy.GlobalPosition);
            GlobalRotation = Mathf.LerpAngle(GlobalRotation, TargetDirection.Angle(), RotationSpeed);
        }

        ContinuousWeaponLogic.Input(new ContinuousWeaponLogic.Input.PhysicsProcess(delta, GetObstructionDistance()));
    }

    /// <summary>
    /// 照射の始まりと終わりを効果音のために伝える（船の武器だけ）
    /// </summary>
    private void NotifyBeam(bool active)
    {
        if (IsPlayerOwned && Auxiliary is not { BySkill: true })
        {
            BattleRepo.NotifyPlayerBeamChanged(this.SlotIndex(), MountedType, active);
        }
    }

    /// <summary>
    /// 照射の先頭を遮る障害物までの距離（武器ローカル座標）を返す。遮られない場合は無限大
    /// </summary>
    protected virtual float GetObstructionDistance() => float.PositiveInfinity;

    /// <summary>
    /// 到達距離が更新された時の処理（派生クラスで形状を更新する）
    /// </summary>
    protected virtual void OnReachChanged(float reach)
    {
    }

    /// <summary>
    /// ダメージを与えた時の処理（派生クラスで枝分かれなどを足す）
    /// </summary>
    /// <param name="hits">当たった敵（武器に近い順）</param>
    /// <param name="multiplier">威力倍率</param>
    /// <summary>
    /// 研究の「多連射」で上がる威力の倍率（射線を増やせる武器だけ）
    /// </summary>
    protected virtual float LinePower => 1f;

    protected virtual void OnDamageDealt(IReadOnlyList<Area2D> hits, float multiplier)
    {
    }

    /// <summary>
    /// 進化の今の段階の強さ（プレイヤーの武器のみ。進化していなければ数も威力も 0）
    /// </summary>
    protected EvolutionStep StepOf(Evolution evolution) => IsPlayerOwned ? BattleRepo.Research.Value.StepOf(evolution) : default;

    /// <summary>
    /// 研究とスキルで伸びた、今の最大到達距離（武器ローカル座標）
    /// </summary>
    protected float CurrentMaxReach => MaxReach * BattleRepo.Research.Value.ReachMultiplier * (1f + BattleRepo.Buff.Range);

    /// <summary>
    /// スキルの効果の変化（索敵の範囲も射程に合わせる）
    /// </summary>
    private void OnBuffChanged() => Radar.SetRangeScale(1f + BattleRepo.Buff.Range);

    /// <summary>
    /// 照射が止まった時の処理（派生クラスで形状を隠す）
    /// </summary>
    protected virtual void OnChannelEnded()
    {
    }

    /// <summary>
    /// 敵発見イベントファンクション
    /// </summary>
    public void OnSearched()
    {
        // 武器特性で撃てない間は照射を始めない
        if (!CanChannel())
        {
            return;
        }
        ContinuousWeaponLogic.Input(new ContinuousWeaponLogic.Input.StartChannel());
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public void SetActive(bool active) => Radar.SetActive(active);

    /// <summary>
    /// 敵を捕捉しているか
    /// </summary>
    private bool HasTarget() => Radar.OnAreaEnemies.Count > 0;

    /// <summary>
    /// 武器特性が撃てる状態に戻った時、敵がいれば照射を再開する
    /// </summary>
    private void OnTraitReleased() => ResumeIfPossible();

    /// <summary>
    /// 照射できるか（武器特性が撃てる状態。作業クルー不在時も自動攻撃モードで照射する）
    /// </summary>
    private bool CanChannel() => WeaponTrait.CanFire;

    /// <summary>
    /// 照射できる状態で敵がいれば照射を再開する
    /// </summary>
    private void ResumeIfPossible()
    {
        if (CanChannel() && HasTarget())
        {
            ContinuousWeaponLogic.Input(new ContinuousWeaponLogic.Input.StartChannel());
        }
    }

    /// <summary>
    /// 銃座の操作者の変化
    /// </summary>
    private void OnStationChanged(int station)
    {
        if (station != StationIndex)
        {
            return;
        }
        ApplyCrewBonus();
        ResumeIfPossible();
    }

    /// <summary>
    /// クルーの補正をダメージ間隔・停止時間に反映する
    /// </summary>
    /// <summary>
    /// 撃てない時間に、クルーと研究（装填高速化）の補正を掛ける（プレイヤーの武器のみ研究が効く）
    /// </summary>
    private void ApplyLockTimeScale()
    {
        float research = IsPlayerOwned ? BattleRepo.Research.Value.LockTimeMultiplier : 1f;
        WeaponTrait.SetLockTimeScale(_crewBonus.LockTimeMultiplier * research);
    }

    private void ApplyCrewBonus()
    {
        _crewBonus = CrewRepo.BonusFor(StationIndex, Kind);
        ContinuousWeaponLogic.Overwrite(new ContinuousWeaponLogic.Settings(
            ExtendSpeed, MaxReach, DamageInterval * _crewBonus.FireIntervalMultiplier));
        ApplyLockTimeScale();
    }

    /// <summary>
    /// 敵の数を報告する（照射していない間も指揮官の判断に使う）
    /// </summary>
    public void OnProcess(double delta) => CrewRepo.ReportThreat(StationIndex, Radar.OnAreaEnemies.Count);

    /// <summary>
    /// 敵未発見イベントファンクション
    /// </summary>
    public void OnNotSearched()
    {
        ContinuousWeaponLogic.Input(new ContinuousWeaponLogic.Input.StopChannel());
    }

    public void OnExitTree()
    {
        WeaponTrait.Released -= OnTraitReleased;
        BattleRepo.BuffChanged -= OnBuffChanged;
        BattleRepo.ResearchChanged -= ApplyLockTimeScale;
        if (StationIndex >= 0)
        {
            CrewRepo.StationChanged -= OnStationChanged;
        }
        ContinuousWeaponBinding.Dispose();
        ((IDisposable)ContinuousWeaponLogic).Dispose();
    }
}
