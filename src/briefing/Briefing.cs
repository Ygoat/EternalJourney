namespace EternalJourney.Briefing;

using System;
using System.Collections.Generic;
using Chickensoft.AutoInject;
using Chickensoft.GodotNodeInterfaces;
using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;
using EternalJourney.App.Domain;
using EternalJourney.Briefing.State;
using EternalJourney.BuildPicker;
using EternalJourney.Cores.Models.Ui;
using EternalJourney.InfoPanel;
using EternalJourney.UiFx;
using Godot;

/// <summary>
/// 出撃前の装備一覧のインターフェース
/// </summary>
public interface IBriefing : IControl
{
}

/// <summary>
/// 出撃前の画面（タイトルのクイックスタートから開く。ビルドを選ぶ画面と、中身を見る画面がある）
/// </summary>
[Meta(typeof(IAutoNode))]
public partial class Briefing : Control, IBriefing
{
    public override void _Notification(int what) => this.Notify(what);

    #region State
    public IBriefingLogic Logic { get; set; } = default!;

    public LogicBlock.Binding Binding { get; set; } = default!;
    #endregion State

    #region Exports
    /// <summary>
    /// タイルの文字サイズ
    /// </summary>
    [Export]
    public int TileFontSize { get; set; } = 28;

    /// <summary>
    /// 装備のタイルの高さ（絵を左、名前を右に置いた横長の形）
    /// </summary>
    [Export]
    public float TileHeight { get; set; } = 108f;
    #endregion Exports

    #region Nodes
    /// <summary>
    /// ビルドを選ぶ画面
    /// </summary>
    [Node]
    public IBuildPicker BuildPicker { get; set; } = default!;

    /// <summary>
    /// 選んだビルドの中身を見る画面
    /// </summary>
    [Node]
    public IControl LoadoutPage { get; set; } = default!;

    [Node]
    public ILabel TitleLabel { get; set; } = default!;

    /// <summary>
    /// ステージと船を並べる所
    /// </summary>
    [Node]
    public HBoxContainer RouteList { get; set; } = default!;

    [Node]
    public GridContainer WeaponList { get; set; } = default!;

    [Node]
    public GridContainer SkillList { get; set; } = default!;

    [Node]
    public GridContainer CrewList { get; set; } = default!;

    /// <summary>
    /// 起こせる掛け合わせの札
    /// </summary>
    [Node]
    public ISynergyTags SynergyTags { get; set; } = default!;

    [Node]
    public IInfoPanel InfoPanel { get; set; } = default!;

    [Node]
    public IButton BackButton { get; set; } = default!;

    [Node]
    public IButton StartButton { get; set; } = default!;
    #endregion Nodes

    #region Dependencies
    [Dependency]
    public IAppRepo AppRepo => this.DependOn<IAppRepo>(() => new AppRepo());

    [Dependency]
    public ISaveRepo SaveRepo => this.DependOn<ISaveRepo>(() => new SaveRepo());

    [Dependency]
    public IProgressRepo ProgressRepo => this.DependOn<IProgressRepo>(() => new ProgressRepo(new SaveRepo(), new AppRepo()));
    #endregion Dependencies

    private readonly List<Button> _tiles = new();

    public void Setup()
    {
        Logic = new BriefingLogic();
        Binding = Logic.Bind();
    }

    public void OnResolved()
    {
        Logic.Set(AppRepo);
        Logic.Set(SaveRepo);
        Logic.Set(ProgressRepo);
        Binding
            .OnOutput((in BriefingLogic.Output.VisibilityChanged output) => Visible = output.Visible)
            .OnOutput((in BriefingLogic.Output.PageChanged output) =>
            {
                BuildPicker.Visible = output.Choosing;
                LoadoutPage.Visible = !output.Choosing;
            })
            .OnOutput((in BriefingLogic.Output.BuildsChanged output) => BuildPicker.ShowSlots(output.Builds))
            .OnOutput((in BriefingLogic.Output.BuildSelectionChanged output) =>
                BuildPicker.ShowSelection(output.Selected, output.Info, "Select", output.CanConfirm))
            .OnOutput((in BriefingLogic.Output.ItemsChanged output) =>
            {
                TitleLabel.Text = output.Name;
                ShowTiles(output.Items);
                SynergyTags.Show(output.Synergies);
            })
            .OnOutput((in BriefingLogic.Output.SelectionChanged output) =>
            {
                for (int i = 0; i < _tiles.Count; i++)
                {
                    _tiles[i].SetPressedNoSignal(i == output.Selected);
                }
                InfoPanel.SetEntries(new[] { output.Info });
            });
        BackButton.Pressed += OnBackPressed;
        BuildPicker.SlotPressed += OnBuildSelected;
        BuildPicker.ActionPressed += OnBuildConfirmed;
        BuildPicker.BackPressed += OnBackPressed;
        StartButton.Pressed += OnStartPressed;
        Logic.Start<BriefingState.Closed>();
    }

    private Container ListOf(EquipmentSection section) => section switch
    {
        EquipmentSection.Weapon => WeaponList,
        EquipmentSection.Skill => SkillList,
        EquipmentSection.Crew => CrewList,
        _ => RouteList,
    };

    private void ShowTiles(IReadOnlyList<EquipmentSlot> items)
    {
        foreach (Button tile in _tiles)
        {
            tile.GetParent().RemoveChild(tile);
            tile.QueueFree();
        }
        _tiles.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            Button tile = CreateTile(i, items[i]);
            ListOf(items[i].Section).AddChild(tile);
            _tiles.Add(tile);
        }
    }

    private Button CreateTile(int index, EquipmentSlot item)
    {
        // ステージと船は大きな絵を上に、装備は絵を左に置いて名前を大きく見せる
        bool picture = item.Section == EquipmentSection.Route;
        var button = new Button
        {
            Text = item.Label,
            Icon = GD.Load<Texture2D>(item.Info.IconPath),
            CustomMinimumSize = new Vector2(0f, picture ? 0f : TileHeight),
            ToggleMode = true,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = 1f,
            // 名前の長さで幅が変わらないようにする
            ClipText = true,
            ThemeTypeVariation = "BayButton",
            IconAlignment = picture ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            VerticalIconAlignment = picture ? VerticalAlignment.Top : VerticalAlignment.Center,
            // なぞったときに一覧を送れるようにする
            MouseFilter = MouseFilterEnum.Pass,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        button.AddThemeFontSizeOverride("font_size", TileFontSize);
        EffectColors.Tint(button, item.Info.Tone);
        // ボタンはこのノードと一緒に破棄されるため、購読解除は不要
        button.MouseEntered += () => Logic.Input(new BriefingLogic.Input.ItemSelected(index));
        button.Pressed += () =>
        {
            // 押しても選択は外さない
            button.SetPressedNoSignal(true);
            Logic.Input(new BriefingLogic.Input.ItemSelected(index));
        };
        return button;
    }

    private void OnBackPressed() => Logic.Input(new BriefingLogic.Input.BackPressed());

    private void OnBuildSelected(int index) => Logic.Input(new BriefingLogic.Input.BuildSelected(index));

    private void OnBuildConfirmed() => Logic.Input(new BriefingLogic.Input.BuildConfirmed());

    private void OnStartPressed() => Logic.Input(new BriefingLogic.Input.StartPressed());

    public void OnExitTree()
    {
        BackButton.Pressed -= OnBackPressed;
        BuildPicker.SlotPressed -= OnBuildSelected;
        BuildPicker.ActionPressed -= OnBuildConfirmed;
        BuildPicker.BackPressed -= OnBackPressed;
        StartButton.Pressed -= OnStartPressed;
        Binding.Dispose();
        ((IDisposable)Logic).Dispose();
    }
}
