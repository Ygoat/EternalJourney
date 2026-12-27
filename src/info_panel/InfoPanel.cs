namespace EternalJourney.InfoPanel;

using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using EternalJourney.Cores.Models.Ui;
using Godot;

/// <summary>
/// 説明パネルインターフェース
/// </summary>
public interface IInfoPanel : IPanelContainer
{
    /// <summary>
    /// 表示する項目を差し替える
    /// </summary>
    void SetEntries(IReadOnlyList<InfoEntry> entries);
}

/// <summary>
/// 選択画面の説明パネル。項目ごとに InfoEntryView を並べ、切り替え時に軽くスライドインさせる
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class InfoPanel : PanelContainer, IInfoPanel
{
    public override void _Notification(int what) => this.Notify(what);

    #region Exports
    /// <summary>
    /// 1項目分のシーン
    /// </summary>
    [Export]
    public PackedScene EntryScene { get; set; } = default!;

    /// <summary>
    /// 項目の区切り線の色
    /// </summary>
    [Export]
    public Color SeparatorColor { get; set; } = new(0.3f, 0.75f, 1f, 0.25f);

    /// <summary>
    /// スライドインの距離（px）
    /// </summary>
    [Export]
    public float SlideDistance { get; set; } = 18f;

    /// <summary>
    /// スライドインの時間（秒）
    /// </summary>
    [Export]
    public float SlideDuration { get; set; } = 0.18f;

    /// <summary>
    /// 項目ごとの表示の遅れ（秒）
    /// </summary>
    [Export]
    public float StaggerDelay { get; set; } = 0.04f;

    /// <summary>
    /// この数以上の項目を並べるときは詰めた表示にする
    /// </summary>
    [Export]
    public int CompactThreshold { get; set; } = 3;
    #endregion Exports

    #region Nodes
    [Node]
    public IVBoxContainer Entries { get; set; } = default!;
    #endregion Nodes

    /// <summary>
    /// 内容が切り替わったときに走る光の帯（最初の表示時に作る）
    /// </summary>
    private InfoScanFx? _scan;

    private Tween? _flashTween;

    public void SetEntries(IReadOnlyList<InfoEntry> entries)
    {
        PlayRefresh();
        foreach (Node child in Entries.GetChildren())
        {
            Entries.RemoveChild(child);
            child.QueueFree();
        }
        bool compact = entries.Count >= CompactThreshold;
        Entries.AddThemeConstantOverride("separation", compact ? 8 : 14);
        for (int i = 0; i < entries.Count; i++)
        {
            if (i > 0)
            {
                Entries.AddChild(CreateSeparator());
            }
            var view = EntryScene.Instantiate<InfoEntryView>();
            view.Apply(entries[i], compact);
            Entries.AddChild(view);
            PlayAppear(view, i);
            view.PlayReveal(i * StaggerDelay);
        }
    }

    /// <summary>
    /// パネルの枠を一瞬明るくし、光の帯を走らせる
    /// </summary>
    private void PlayRefresh()
    {
        if (_scan == null)
        {
            _scan = new InfoScanFx();
            AddChild(_scan);
        }
        _scan.Play();
        // 枠と背景だけを光らせる（中の文字は SelfModulate の影響を受けない）
        _flashTween?.Kill();
        SelfModulate = new Color(1.8f, 1.8f, 1.8f);
        _flashTween = CreateTween();
        _flashTween.TweenProperty(this, "self_modulate", Colors.White, 0.35f).SetEase(Tween.EaseType.Out);
    }

    private HSeparator CreateSeparator()
    {
        var separator = new HSeparator();
        var line = new StyleBoxLine { Color = SeparatorColor, Thickness = 1 };
        separator.AddThemeStyleboxOverride("separator", line);
        return separator;
    }

    /// <summary>
    /// 項目を少しずつずらして、左からスライドインさせる
    /// </summary>
    private void PlayAppear(Control view, int index)
    {
        view.Modulate = new Color(1f, 1f, 1f, 0f);
        Tween tween = view.CreateTween();
        tween.SetParallel();
        float delay = index * StaggerDelay;
        tween.TweenProperty(view, "modulate:a", 1f, SlideDuration).SetDelay(delay);
        // view 自体の位置は VBox が決めるため、中身の子を横にずらして動きを出す
        Vector2 slide = new(-SlideDistance, 0f);
        tween.TweenMethod(Callable.From<float>(t => SetDrawOffset(view, slide * (1f - t))), 0f, 1f, SlideDuration)
            .SetDelay(delay).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
    }

    /// <summary>
    /// コンテナのレイアウトを崩さずに見た目だけずらす
    /// </summary>
    private static void SetDrawOffset(Control view, Vector2 offset)
    {
        foreach (Node child in view.GetChildren())
        {
            if (child is Control control)
            {
                control.Position = new Vector2(offset.X, control.Position.Y);
            }
        }
    }
}
