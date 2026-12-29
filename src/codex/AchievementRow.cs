namespace EternalJourney.Codex;

using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Codex.State;
using Godot;

/// <summary>
/// 実績の1行インターフェース
/// </summary>
public interface IAchievementRow : IPanelContainer
{
    /// <summary>
    /// 表示内容を反映する（ツリーに追加した後に呼ぶ）
    /// </summary>
    void Apply(CodexLogic.AchievementRowView view);
}

/// <summary>
/// 実績の1行（文字列はロジックが組み立てたものをそのまま出す）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class AchievementRow : PanelContainer, IAchievementRow
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 行の枠（AchievementLook の順）
    /// </summary>
    [Export]
    public Godot.Collections.Array<StyleBox> Panels { get; set; } = new();

    /// <summary>
    /// 行の明るさ（AchievementLook の順）
    /// </summary>
    [Export]
    public Godot.Collections.Array<Color> Tints { get; set; } = new();
    #endregion Exports

    #region Nodes
    [Node]
    public ILabel NameLabel { get; set; } = default!;

    [Node]
    public ILabel DescriptionLabel { get; set; } = default!;

    [Node]
    public ITextureProgressBar Bar { get; set; } = default!;

    [Node]
    public ILabel ProgressLabel { get; set; } = default!;

    [Node]
    public ILabel RewardLabel { get; set; } = default!;

    [Node]
    public ITextureRect CoreIcon { get; set; } = default!;
    #endregion Nodes

    public void Apply(CodexLogic.AchievementRowView view)
    {
        NameLabel.Text = view.Name;
        DescriptionLabel.Text = view.Description;
        Bar.Value = view.Ratio;
        ProgressLabel.Text = view.Progress;
        RewardLabel.Text = view.Reward;
        CoreIcon.Visible = view.Look != AchievementLook.Claimed;
        AddThemeStyleboxOverride("panel", Panels[(int)view.Look]);
        Modulate = Tints[(int)view.Look];
    }
}
