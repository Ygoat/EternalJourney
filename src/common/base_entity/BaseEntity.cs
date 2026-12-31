namespace EternalJourney.Common.BaseEntity;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.App.Domain;
using EternalJourney.Common.Traits;
using EternalJourney.Cores.Models.Skill;
using Godot;

/// <summary>
/// ベースエンティティインターフェース
/// </summary>
public interface IBaseEntity : IArea2D
{
    public Status Status { get; set; }

    /// <summary>
    /// プレイヤー所有かどうか
    /// </summary>
    public bool IsPlayerOwned { get; set; }

    /// <summary>
    /// 指定スキルターゲットのスキル効果を適用すべきか判定する
    /// </summary>
    public bool ShouldApplySkillEffect(SkillTarget activeTarget, SkillTarget requiredTarget);

    /// <summary>
    /// from から狙うときの位置（グローバル座標）。大きな船は、いちばん近い部位を返す
    /// </summary>
    public Vector2 AimPointFrom(Vector2 from);
}

/// <summary>
/// ベースエンティティクラス
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class BaseEntity : Area2D, IBaseEntity
{
    public override void _Notification(int what) => this.Notify(what);

    /// <summary>
    /// ステータス
    /// </summary>
    [Export]
    public Status Status { get; set; } = new Status();

    /// <summary>
    /// プレイヤー所有かどうか（デフォルト: true）
    /// </summary>
    public bool IsPlayerOwned { get; set; } = true;

    /// <summary>
    /// 自機所有かつスキルターゲットが一致する場合のみスキル効果を適用する
    /// </summary>
    public bool ShouldApplySkillEffect(SkillTarget activeTarget, SkillTarget requiredTarget) =>
        IsPlayerOwned && activeTarget.HasFlag(requiredTarget);

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public virtual Vector2 AimPointFrom(Vector2 from) => GlobalPosition;

    /// <summary>
    /// デバッグ情報表示用のラベル（出すときだけ作る。弾や敵は数が多いので、ふだんは持たない）
    /// </summary>
    private Label? _debugLabel;

    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>();

    public virtual void OnReady()
    {
    }

    public virtual void Setup()
    {
    }

    public virtual void OnResolved()
    {
        if (ShowsDebug && AppRepo.IsDebugMode)
        {
            _debugLabel = new Label { TopLevel = true };
            _debugLabel.AddThemeColorOverride("font_color", Colors.Green);
            AddChild(_debugLabel);
        }
    }

    /// <summary>
    /// デバッグ情報を出すか（数の多い弾などは、敵の表示が埋もれるので出さない）
    /// </summary>
    protected virtual bool ShowsDebug => false;

    /// <summary>
    /// デバッグ情報に足す、種類ごとの詳しい状態
    /// </summary>
    protected virtual string DebugDetail => "";

    public virtual void OnPhysicsProcess(double delta)
    {
        if (_debugLabel == null)
        {
            return;
        }
        _debugLabel.Position = GlobalPosition;
        _debugLabel.Text =
        $"MaxDur:{Status.MaxDur} Dur:{Status.CurrentDur:F1}\n" +
        $"Atk:{Status.Atk} Spd:{Status.Spd}\n" +
        $"Def:{Status.Def} Size:{Status.Size}" + DebugDetail;
    }
}
