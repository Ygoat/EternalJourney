namespace EternalJourney.ResultUI;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.ResultUI.State;
using Godot;

/// <summary>
/// クイック強化のウィンドウのインターフェース
/// </summary>
public interface IQuickUpgradePanel : IControl
{
    /// <summary>
    /// OK が押された
    /// </summary>
    event Action? Confirmed;

    /// <summary>
    /// やめるが押された
    /// </summary>
    event Action? Cancelled;

    /// <summary>
    /// 強化の内容を出す（null なら閉じる）
    /// </summary>
    void ShowUpgrade(ResultUILogic.UpgradeView? view);

    /// <summary>
    /// 次の戦闘までの秒読みを出す（空なら出さない）
    /// </summary>
    void ShowCountdown(string text);
}

/// <summary>
/// クイック強化のウィンドウ（強化前と強化後の差分を並べる。何を強化するかは ResultUILogic が決める）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class QuickUpgradePanel : Control, IQuickUpgradePanel
{
    public override void _Notification(int what) => this.Notify(what);

    #region Signals
    /// <inheritdoc/>
    public event Action? Confirmed;

    /// <inheritdoc/>
    public event Action? Cancelled;
    #endregion Signals

    #region Exports
    /// <summary>
    /// 絵の大きさ（px）
    /// </summary>
    [Export]
    public float IconSize { get; set; } = 44f;

    /// <summary>
    /// 名前とレベルの文字サイズ
    /// </summary>
    [Export]
    public int NameFontSize { get; set; } = 26;

    /// <summary>
    /// 効果の文字サイズ
    /// </summary>
    [Export]
    public int EffectFontSize { get; set; } = 22;

    /// <summary>
    /// 一覧の高さの上限（px）。これより長いときは送って読む
    /// </summary>
    [Export]
    public float MaxListHeight { get; set; } = 930f;

    /// <summary>
    /// 自動で強化した知らせで、長い一覧を下まで送る時間（秒）
    /// </summary>
    [Export]
    public float AutoScrollTime { get; set; } = 1.5f;

    /// <summary>
    /// 一覧を送り始めるまでの時間（秒）
    /// </summary>
    [Export]
    public float AutoScrollDelay { get; set; } = 0.7f;
    #endregion Exports

    #region Nodes
    [Node]
    public ILabel UpgradeTitle { get; set; } = default!;

    [Node]
    public ILabel CostLabel { get; set; } = default!;

    [Node]
    public ScrollContainer UpgradeScroll { get; set; } = default!;

    [Node]
    public VBoxContainer UpgradeRows { get; set; } = default!;

    [Node]
    public ILabel UpgradeCountdown { get; set; } = default!;

    [Node]
    public IControl UpgradeActions { get; set; } = default!;

    [Node]
    public IButton UpgradeOkButton { get; set; } = default!;

    [Node]
    public IButton UpgradeCancelButton { get; set; } = default!;
    #endregion Nodes

    private static readonly Color LevelColor = new(1f, 0.84f, 0.3f);

    private static readonly Color EffectColor = new(0.55f, 1f, 0.75f);

    private Tween? _scrollTween;

    public void OnReady()
    {
        UpgradeOkButton.Pressed += OnOkPressed;
        UpgradeCancelButton.Pressed += OnCancelPressed;
    }

    /// <inheritdoc/>
    public void ShowUpgrade(ResultUILogic.UpgradeView? view)
    {
        Visible = view is not null;
        _scrollTween?.Kill();
        if (view is null)
        {
            return;
        }
        UpgradeTitle.Text = view.Title;
        CostLabel.Text = view.Cost;
        UpgradeActions.Visible = view.Confirming;
        SetRows(view.Rows);
        float height = UpgradeRows.GetCombinedMinimumSize().Y;
        UpgradeScroll.CustomMinimumSize = new Vector2(0f, Mathf.Min(height, MaxListHeight));
        UpgradeScroll.ScrollVertical = 0;
        // 知らせはすぐに閉じるので、入りきらない分は自動で送って見せる
        if (!view.Confirming && height > MaxListHeight)
        {
            _scrollTween = CreateTween();
            _scrollTween.TweenProperty(UpgradeScroll, "scroll_vertical", Mathf.CeilToInt(height - MaxListHeight), AutoScrollTime)
                .SetDelay(AutoScrollDelay);
        }
    }

    /// <inheritdoc/>
    public void ShowCountdown(string text)
    {
        UpgradeCountdown.Text = text;
        UpgradeCountdown.Visible = text.Length > 0;
    }

    private void SetRows(IReadOnlyList<ResultUILogic.UpgradeRow> rows)
    {
        foreach (Node child in UpgradeRows.GetChildren())
        {
            UpgradeRows.RemoveChild(child);
            child.QueueFree();
        }
        foreach (ResultUILogic.UpgradeRow row in rows)
        {
            UpgradeRows.AddChild(CreateRow(row));
        }
    }

    /// <summary>
    /// 1行分（左に絵、右の上段に名前とレベル、下段に効果）
    /// </summary>
    private HBoxContainer CreateRow(ResultUILogic.UpgradeRow row)
    {
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 12);
        line.AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>(row.IconPath),
            CustomMinimumSize = new Vector2(IconSize, IconSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        });
        var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        // 文字の上下の空きが広いので、名前と効果を近づける
        text.AddThemeConstantOverride("separation", -6);
        var head = new HBoxContainer();
        Label name = CreateLabel(row.Name, NameFontSize, Colors.White);
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(name);
        head.AddChild(CreateLabel(row.Level, NameFontSize, LevelColor));
        text.AddChild(head);
        text.AddChild(CreateLabel(row.Effect, EffectFontSize, EffectColor));
        line.AddChild(text);
        // 送るときの棒に文字が付かないよう、右を少し空ける
        line.AddChild(new Control { CustomMinimumSize = new Vector2(4f, 0f) });
        return line;
    }

    private static Label CreateLabel(string text, int fontSize, Color color)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private void OnOkPressed() => Confirmed?.Invoke();

    private void OnCancelPressed() => Cancelled?.Invoke();

    public void OnExitTree()
    {
        UpgradeOkButton.Pressed -= OnOkPressed;
        UpgradeCancelButton.Pressed -= OnCancelPressed;
    }
}
